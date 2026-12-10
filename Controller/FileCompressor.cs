using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Windows.Media.Imaging;

namespace SmartFile.Controller
{
	internal enum CompressionMode { Zip, Jpeg }

	/// <summary>비교 창에서 준비한 파일을 그대로 저장. 미리보기와 실제 결과가 달라지지 않게 처리</summary>
	internal class FileCompressor
	{
		/// <summary>선택한 압축 방식으로 비교용 임시 결과 생성</summary>
		internal CompressionBatch Prepare(IReadOnlyList<FileItem> files, CompressionMode mode, int quality,
			string archiveName, CancellationToken token, IProgress<(int completed, int total)> progress = null)
		{
			if (files == null || files.Count == 0) throw new ArgumentException("압축할 파일이 없습니다.");
			if (mode != CompressionMode.Zip && mode != CompressionMode.Jpeg) throw new ArgumentException("지원하지 않는 압축 방식입니다.");
			if (quality < 1 || quality > 100) throw new ArgumentOutOfRangeException(nameof(quality));
			if (mode == CompressionMode.Zip && (string.IsNullOrWhiteSpace(archiveName)
				|| archiveName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || archiveName == "." || archiveName == ".."))
				throw new ArgumentException("ZIP 파일 이름을 확인해주세요.");
			var batch = new CompressionBatch(mode);
			try
			{
				if (mode == CompressionMode.Zip) PrepareZip(batch, files, archiveName, token, progress);
				else
				{
					foreach (var file in files)
					{
						token.ThrowIfCancellationRequested();
						var item = new CompressionItem(file.FilePath, file.FileName);
						batch.Items.Add(item);
						try { PrepareJpeg(batch, item, quality, token); }
						catch (OperationCanceledException) { throw; }
						catch (Exception ex) { item.ErrorMessage = ex.Message; }
						progress?.Report((batch.Items.Count, files.Count));
					}
				}
				token.ThrowIfCancellationRequested();
				return batch;
			}
			catch { batch.Dispose(); throw; }
		}

		/// <summary>JPEG 압축본 준비. 용량이 줄지 않으면 원본 내용 사용</summary>
		private void PrepareJpeg(CompressionBatch batch, CompressionItem item, int quality, CancellationToken token)
		{
			string extension = Path.GetExtension(item.InputPath);
			if (!string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase)
				&& !string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase))
				throw new NotSupportedException("용량 줄이기는 JPG/JPEG만 지원합니다.");
			// 원본도 임시로 보관해서 비교 도중 원본이 바뀌어도 같은 내용으로 확인/저장
			item.OriginalPath = batch.NewTempPath();
			using (var input = new FileStream(item.InputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
			using (var original = File.Create(item.OriginalPath)) Copy(input, original, token);
			item.BeforeSize = new FileInfo(item.OriginalPath).Length;
			string encodedPath = batch.NewTempPath();
			using (var input = File.OpenRead(item.OriginalPath))
			{
				var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
				if (!(decoder is JpegBitmapDecoder)) throw new NotSupportedException("실제 JPEG 이미지가 아닙니다.");
				token.ThrowIfCancellationRequested();
				var encoder = new JpegBitmapEncoder() { QualityLevel = quality };
				encoder.Frames.Add(BitmapFrame.Create(decoder.Frames[0]));
				using (var output = File.Create(encodedPath)) encoder.Save(output);
			}
			item.KeptOriginal = new FileInfo(encodedPath).Length >= item.BeforeSize;
			item.TempPath = item.KeptOriginal ? item.OriginalPath : encodedPath;
			item.AfterSize = new FileInfo(item.TempPath).Length;
			item.OutputName = Path.GetFileNameWithoutExtension(item.FileName) + "_compressed" + extension;
		}

		/// <summary>선택 파일을 임시 ZIP으로 묶고 중복 파일명은 번호로 구분</summary>
		private void PrepareZip(CompressionBatch batch, IReadOnlyList<FileItem> files, string archiveName,
			CancellationToken token, IProgress<(int completed, int total)> progress)
		{
			var item = new CompressionItem(files[0].FilePath, "선택 파일 " + files.Count + "개")
			{
				OutputName = archiveName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? archiveName : archiveName + ".zip"
			};
			batch.Items.Add(item);
			string tempPath = batch.NewTempPath();
			try
			{
				var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				using (var output = File.Create(tempPath))
				using (var archive = new ZipArchive(output, ZipArchiveMode.Create))
				{
					int completed = 0;
					foreach (var file in files)
					{
						token.ThrowIfCancellationRequested();
						string name = file.FileName;
						for (int i = 1; !names.Add(name); i++)
							name = Path.GetFileNameWithoutExtension(file.FileName) + " (" + i + ")" + Path.GetExtension(file.FileName);
						using (var input = new FileStream(file.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
						using (var entry = archive.CreateEntry(name, CompressionLevel.Optimal).Open())
						{
							item.BeforeSize += input.Length;
							Copy(input, entry, token);
						}
						item.EntryNames.Add(name);
						progress?.Report((++completed, files.Count));
					}
				}
				item.TempPath = tempPath;
				item.AfterSize = new FileInfo(tempPath).Length;
			}
			catch (OperationCanceledException) { throw; }
			catch (Exception ex) { item.ErrorMessage = "ZIP 생성 실패: " + ex.Message; }
		}

		/// <summary>미리 준비한 결과를 새 파일로 저장. 실패 시 이번에 생성한 불완전한 파일만 제거</summary>
		internal List<ImageConvertResult> Save(CompressionBatch batch, string directory, IProgress<ImageConvertResult> progress = null, bool keepOriginal = true)
		{
			if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("저장 폴더를 찾을 수 없습니다.");
			var results = new List<ImageConvertResult>();
			foreach (var item in batch.Items)
			{
				string outputPath = null;
				string error = item.ErrorMessage;
				string warning = null;
				if (item.IsReady)
				{
					try { outputPath = SaveFile(item.TempPath, directory, item.OutputName); }
					catch (Exception ex) { error = ex.Message; }
				}
				if (outputPath != null && batch.Mode == CompressionMode.Jpeg && !keepOriginal)
				{
					try { DeleteOriginal(item); }
					catch (Exception ex) { warning = "압축본 저장 완료 · 원본 삭제 안 됨: " + ex.Message; }
				}
				var result = new ImageConvertResult(item.InputPath, outputPath, error, item.BeforeSize,
					outputPath == null ? (long?)null : item.AfterSize, warning);
				results.Add(result);
				progress?.Report(result);
			}
			return results;
		}

		/// <summary>압축 준비 이후 원본 내용이 바뀌었다면 삭제하지 않고 보관</summary>
		private void DeleteOriginal(CompressionItem item)
		{
			using (var source = new FileStream(item.InputPath, FileMode.Open, FileAccess.Read, FileShare.Delete))
			using (var snapshot = File.OpenRead(item.OriginalPath))
			{
				if (source.Length != snapshot.Length) throw new IOException("비교 준비 이후 원본 파일이 변경되었습니다.");
				byte[] buffer = new byte[81920], compare = new byte[81920];
				int read;
				while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
				{
					int offset = 0;
					while (offset < read)
					{
						int copied = snapshot.Read(compare, offset, read - offset);
						if (copied == 0) throw new IOException("원본 파일 내용을 확인할 수 없습니다.");
						offset += copied;
					}
					for (int i = 0; i < read; i++)
						if (buffer[i] != compare[i]) throw new IOException("비교 준비 이후 원본 파일이 변경되었습니다.");
				}
				File.Delete(item.InputPath);
			}
		}

		/// <summary>임시 결과를 저장 폴더로 복사. 같은 이름은 번호를 붙여 저장</summary>
		private string SaveFile(string tempPath, string directory, string name)
		{
			for (int i = 0; ; i++)
			{
				string path = Path.Combine(directory, Path.GetFileNameWithoutExtension(name)
					+ (i == 0 ? "" : " (" + i + ")") + Path.GetExtension(name));
				if (Directory.Exists(path)) continue;
				FileStream output;
				try { output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None); }
				catch (IOException) when (File.Exists(path)) { continue; }
				try
				{
					using (output)
					using (var input = File.OpenRead(tempPath)) input.CopyTo(output);
					return path;
				}
				catch
				{
					try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
					throw;
				}
			}
		}

		/// <summary>취소 요청을 확인하면서 스트림 내용을 나누어 복사</summary>
		private void Copy(Stream input, Stream output, CancellationToken token)
		{
			byte[] buffer = new byte[81920];
			int read;
			while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
			{
				token.ThrowIfCancellationRequested();
				output.Write(buffer, 0, read);
			}
		}

		/// <summary>바이트 크기를 B, KB, MB 등의 단위를 가진 문자열로 변환</summary>
		internal static string FormatSize(long bytes)
		{
			double size = bytes;
			string[] units = { "B", "KB", "MB", "GB", "TB" };
			int unit = 0;
			while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
			return size.ToString("0.##") + " " + units[unit];
		}

		/// <summary>처리 전후 용량과 증감 비율을 안내 문자열로 반환</summary>
		internal static string CompareSizes(long before, long after)
		{
			string change = before == after ? "변화 없음" : before > after ? "감소" : "증가";
			string rate = before == 0 ? "" : (Math.Abs((double)before - after) / before * 100).ToString("0.#") + "% ";
			return FormatSize(before) + " → " + FormatSize(after) + "  (" + rate + change + ")";
		}
	}

	/// <summary>비교 창의 임시 결과. 취소하거나 저장을 마치면 해당 작업의 임시 폴더만 정리</summary>
	internal sealed class CompressionBatch : IDisposable
	{
		private readonly string tempDirectory = Path.Combine(Path.GetTempPath(), "SmartFile-" + Guid.NewGuid().ToString("N"));
		/// <summary>압축 방식 설정 후 이번 작업 전용 임시 폴더 생성</summary>
		internal CompressionBatch(CompressionMode mode) { Mode = mode; Directory.CreateDirectory(tempDirectory); }
		internal CompressionMode Mode { get; private set; }
		internal List<CompressionItem> Items { get; } = new List<CompressionItem>();
		/// <summary>작업 임시 폴더 안에서 사용할 중복 없는 파일 경로 반환</summary>
		internal string NewTempPath() => Path.Combine(tempDirectory, Guid.NewGuid().ToString("N"));
		/// <summary>이번 작업의 임시 파일과 임시 폴더 정리</summary>
		public void Dispose()
		{
			try { if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true); }
			catch (IOException) { } catch (UnauthorizedAccessException) { }
		}
	}

	/// <summary>파일 하나 또는 ZIP 묶기의 비교 정보와 임시 결과 보관</summary>
	internal class CompressionItem
	{
		/// <summary>입력 경로와 비교 화면에 표시할 파일명 설정</summary>
		internal CompressionItem(string inputPath, string fileName) { InputPath = inputPath; FileName = fileName; }
		public string InputPath { get; private set; }
		public string FileName { get; private set; }
		public string OutputName { get; internal set; }
		public string ErrorMessage { get; internal set; }
		public long BeforeSize { get; internal set; }
		public long AfterSize { get; internal set; }
		public bool KeptOriginal { get; internal set; }
		public string Description => ErrorMessage ?? (FileCompressor.CompareSizes(BeforeSize, AfterSize) + (KeptOriginal ? " · 원본 품질 유지" : ""));
		internal string OriginalPath { get; set; }
		internal string TempPath { get; set; }
		internal List<string> EntryNames { get; } = new List<string>();
		internal bool IsReady => ErrorMessage == null && TempPath != null;
	}
}
