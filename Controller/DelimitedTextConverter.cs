using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SmartFile.Controller
{
	/// <summary>CSV / TSV / TXT / XLSX의 표 데이터를 변환</summary>
	internal class DelimitedTextConverter
	{
		/// <summary>표 파일을 지정한 형식으로 변환하고 파일별 결과와 진행 상황 반환</summary>
		internal List<ImageConvertResult> ConvertFiles(IReadOnlyList<FileItem> files, string extension,
			string outputDirectory, TextConversionOptions options = null,
			IProgress<(int completed, int total)> progress = null, IProgress<ImageConvertResult> fileProgress = null)
		{
			if (files == null) throw new ArgumentNullException(nameof(files));
			extension = (extension ?? "").TrimStart('.').ToLowerInvariant();
			if (extension != "csv" && extension != "tsv" && extension != "txt" && extension != "xlsx") throw new ArgumentException("지원하지 않는 출력 형식입니다.", nameof(extension));
			if (!Directory.Exists(outputDirectory)) throw new DirectoryNotFoundException("출력 폴더를 찾을 수 없습니다.");
			options = (options ?? new TextConversionOptions()).CreateSnapshot();
			// 인코딩 객체는 복사해서 처리 도중 외부 변경의 영향을 받지 않도록 사용
			Encoding inputEncoding = TextConversionOptions.StrictEncoding(options.InputEncoding ?? new UTF8Encoding(false, true));
			Encoding outputEncoding = TextConversionOptions.StrictEncoding(options.OutputEncoding ?? new UTF8Encoding(true, true));
			bool detectBom = options.DetectInputBom;
			if (options.TextDelimiter != '\t' && options.TextDelimiter != ',' && options.TextDelimiter != ';' && options.TextDelimiter != '|')
				throw new ArgumentException("지원하지 않는 TXT 구분자입니다.", nameof(options));
			if (options.WorksheetNumber < 1) throw new ArgumentException("시트 번호는 1 이상이어야 합니다.", nameof(options));
			var results = new List<ImageConvertResult>();
			var formats = new ConversionFormats();
			foreach (var file in files)
			{
				try
				{
					if (!formats[file.FileExtension].Contains(extension)) throw new NotSupportedException("지원하지 않는 텍스트 변환 조합입니다.");
					using (var encoded = new MemoryStream())
					{
						string warning = null;
						using (var input = new FileStream(file.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
						{
							if (file.FileExtension.Equals("xlsx", StringComparison.OrdinalIgnoreCase))
							{
								using (var writer = new StreamWriter(encoded, outputEncoding, 1024, true))
									foreach (var row in XlsxTableCodec.ReadRows(input, options.WorksheetNumber, message => warning = message))
										WriteRow(writer, row, GetDelimiter(extension, options.TextDelimiter));
							}
							else
							{
								using (var reader = CreateReader(input, inputEncoding, detectBom))
								{
									var rows = ReadRows(reader, GetDelimiter(file.FileExtension, options.TextDelimiter));
									if (extension == "xlsx") XlsxTableCodec.WriteRows(rows, encoded);
									else
										using (var writer = new StreamWriter(encoded, outputEncoding, 1024, true))
											foreach (var row in rows) WriteRow(writer, row, GetDelimiter(extension, options.TextDelimiter));
								}
							}
						}
						string path = ImageFileConverter.SaveFile(encoded, outputDirectory, Path.GetFileNameWithoutExtension(file.FileName), extension);
						results.Add(new ImageConvertResult(file.FilePath, path, null, warningMessage: warning));
					}
				}
				catch (DecoderFallbackException)
				{
					results.Add(new ImageConvertResult(file.FilePath, null, "입력 인코딩으로 읽을 수 없습니다. 현재 기본값은 BOM 자동 판별 / UTF-8입니다."));
				}
				catch (Exception ex) { results.Add(new ImageConvertResult(file.FilePath, null, ex.Message)); }
				fileProgress?.Report(results[results.Count - 1]);
				progress?.Report((results.Count, files.Count));
			}
			return results;
		}

		/// <summary>CSV는 쉼표, TSV는 탭, TXT는 사용자가 지정한 구분자 반환</summary>
		private char GetDelimiter(string extension, char textDelimiter) => extension.Equals("csv", StringComparison.OrdinalIgnoreCase) ? ','
			: extension.Equals("txt", StringComparison.OrdinalIgnoreCase) ? textDelimiter : '\t';

		/// <summary>BOM 판별 후에도 엄격한 디코딩 유지. BOM이 없으면 전달된 입력 인코딩 사용</summary>
		private StreamReader CreateReader(Stream input, Encoding fallback, bool detectBom)
		{
			Encoding encoding = fallback;
			int skip = 0;
			if (detectBom)
			{
				byte[] header = new byte[4];
				int count = input.Read(header, 0, header.Length);
				if (count >= 4 && header[0] == 0xFF && header[1] == 0xFE && header[2] == 0 && header[3] == 0)
				{ encoding = new UTF32Encoding(false, false, true); skip = 4; }
				else if (count >= 4 && header[0] == 0 && header[1] == 0 && header[2] == 0xFE && header[3] == 0xFF)
				{ encoding = new UTF32Encoding(true, false, true); skip = 4; }
				else if (count >= 3 && header[0] == 0xEF && header[1] == 0xBB && header[2] == 0xBF)
				{ encoding = new UTF8Encoding(false, true); skip = 3; }
				else if (count >= 2 && header[0] == 0xFF && header[1] == 0xFE)
				{ encoding = new UnicodeEncoding(false, false, true); skip = 2; }
				else if (count >= 2 && header[0] == 0xFE && header[1] == 0xFF)
				{ encoding = new UnicodeEncoding(true, false, true); skip = 2; }
			}
			// 끝의 잘린 문자도 검출하도록 디코더를 마지막까지 flush해서 검증
			input.Position = skip;
			Decoder decoder = encoding.GetDecoder();
			byte[] bytes = new byte[4096];
			char[] chars = new char[encoding.GetMaxCharCount(bytes.Length)];
			int read;
			while ((read = input.Read(bytes, 0, bytes.Length)) > 0) decoder.GetChars(bytes, 0, read, chars, 0, false);
			decoder.GetChars(bytes, 0, 0, chars, 0, true);
			input.Position = skip;
			return new StreamReader(input, encoding, false);
		}

		/// <summary>따옴표 내부의 구분자/줄바꿈, 이중 따옴표, 빈 셀과 빈 행 보존</summary>
		private IEnumerable<List<string>> ReadRows(TextReader reader, char delimiter)
		{
			var row = new List<string>();
			var cell = new StringBuilder();
			bool quoted = false, closedQuote = false, hasData = false;
			int value;
			while ((value = reader.Read()) != -1)
			{
				char ch = (char)value;
				if (ch == '\0') throw new FormatException("텍스트에 유효하지 않은 NUL 문자가 있습니다.");
				hasData = true;
				if (quoted)
				{
					if (ch != '"') cell.Append(ch);
					else if (reader.Peek() == '"') { reader.Read(); cell.Append('"'); }
					else { quoted = false; closedQuote = true; }
					continue;
				}
				if (ch == delimiter)
				{
					row.Add(cell.ToString()); cell.Clear(); closedQuote = false;
				}
				else if (ch == '\r' || ch == '\n')
				{
					if (ch == '\r' && reader.Peek() == '\n') reader.Read();
					row.Add(cell.ToString()); yield return row;
					row = new List<string>(); cell.Clear(); closedQuote = false; hasData = false;
				}
				else if (closedQuote) throw new FormatException("닫힌 따옴표 뒤에는 구분자나 줄바꿈만 올 수 있습니다.");
				else if (ch == '"')
				{
					if (cell.Length != 0) throw new FormatException("셀 중간에 잘못된 따옴표가 있습니다.");
					quoted = true;
				}
				else cell.Append(ch);
			}
			if (quoted) throw new FormatException("닫히지 않은 따옴표가 있습니다.");
			if (hasData) { row.Add(cell.ToString()); yield return row; }
		}

		/// <summary>구분자와 따옴표를 처리해 표의 한 행을 텍스트로 출력</summary>
		private void WriteRow(TextWriter writer, List<string> row, char delimiter)
		{
			for (int i = 0; i < row.Count; i++)
			{
				if (i > 0) writer.Write(delimiter);
				string cell = row[i];
				// 한 셀짜리 빈 행도 빈 파일과 구별되도록 따옴표 사용
				bool quote = cell.IndexOfAny(new[] { delimiter, '"', '\r', '\n' }) >= 0 || (row.Count == 1 && cell.Length == 0);
				if (quote) writer.Write('"');
				writer.Write(quote ? cell.Replace("\"", "\"\"") : cell);
				if (quote) writer.Write('"');
			}
			writer.Write("\r\n");
		}
	}
}
