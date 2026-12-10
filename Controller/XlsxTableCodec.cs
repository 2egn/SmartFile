using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ClosedXML.Excel;

namespace SmartFile.Controller
{
	/// <summary>Excel 설치 없이 표 데이터 읽기/쓰기. 수식 실행이나 서식 복제는 수행하지 않음</summary>
	internal static class XlsxTableCodec
	{
		/// <summary>행 데이터를 XLSX로 저장. 셀은 문자열로 유지하고 크기 제한 검사</summary>
		internal static void WriteRows(IEnumerable<List<string>> rows, Stream output)
		{
			using (var workbook = new XLWorkbook())
			{
				var sheet = workbook.Worksheets.Add("변환 결과");
				int rowNumber = 0;
				foreach (var row in rows)
				{
					if (++rowNumber > 1048576) throw new NotSupportedException("XLSX의 최대 행 수(1,048,576)를 초과했습니다.");
					if (row.Count > 16384) throw new NotSupportedException("XLSX의 최대 열 수(16,384)를 초과했습니다.");
					for (int column = 0; column < row.Count; column++)
					{
						string value = row[column].Replace("\r\n", "\n").Replace('\r', '\n');
						if (value.Length > 32767) throw new NotSupportedException("XLSX 셀의 최대 문자 수(32,767)를 초과했습니다.");
						var cell = sheet.Cell(rowNumber, column + 1);
						cell.Style.NumberFormat.Format = "@";
						// 문자열로 대입해 앞자리 0, 날짜 형태, =로 시작하는 텍스트를 그대로 유지
						cell.Value = value.StartsWith("'", StringComparison.Ordinal) ? "'" + value : value;
					}
				}
				workbook.SaveAs(output);
			}
		}

		/// <summary>지정한 시트의 행 데이터를 읽고 수식은 저장된 계산값 사용</summary>
		internal static IEnumerable<List<string>> ReadRows(Stream input, int worksheetNumber, Action<string> warning)
		{
			using (var workbook = new XLWorkbook(input))
			{
				if (worksheetNumber < 1 || worksheetNumber > workbook.Worksheets.Count)
					throw new ArgumentException("선택한 " + worksheetNumber + "번 시트가 파일에 없습니다.");
				var sheet = workbook.Worksheet(worksheetNumber);
				var last = sheet.LastCellUsed(XLCellsUsedOptions.Contents);
				if (last == null) yield break;
				int lastRow = last.Address.RowNumber;
				int lastColumn = sheet.LastColumnUsed(XLCellsUsedOptions.Contents).ColumnNumber();
				bool hasFormula = false;
				for (int r = 1; r <= lastRow; r++)
				{
					var row = new List<string>();
					for (int c = 1; c <= lastColumn; c++)
					{
						var cell = sheet.Cell(r, c);
						if (cell.HasFormula)
						{
							hasFormula = true;
							if (cell.CachedValue.IsBlank) throw new NotSupportedException("수식의 저장된 계산값이 없습니다. Excel에서 계산 후 저장한 파일을 사용해주세요. (" + cell.Address + ")");
							row.Add(cell.CachedValue.ToString(CultureInfo.InvariantCulture));
						}
						else row.Add(cell.GetFormattedString(CultureInfo.InvariantCulture));
					}
					yield return row;
				}
				if (hasFormula) warning?.Invoke("수식은 재계산하지 않고 파일에 저장된 계산값을 사용했습니다. 최신 계산값인지 확인해주세요.");
			}
		}
	}
}
