using System.Text;

namespace SmartFile.Controller
{
	/// <summary>화면과 분리된 텍스트 인코딩 옵션. 이후 설정 UI에서 작업별로 전달 가능</summary>
	internal class TextConversionOptions
	{
		// null이면 BOM으로 판별하고, BOM이 없으면 UTF-8 사용. CP949 등의 자동 추측은 하지 않음
		internal Encoding InputEncoding { get; set; }
		internal Encoding OutputEncoding { get; set; } = new UTF8Encoding(true, true);
		internal bool DetectInputBom { get; set; } = true;
		// TXT의 구분자는 사용자가 명시적으로 지정. CSV/TSV는 각각 쉼표/탭 고정
		internal char TextDelimiter { get; set; } = '\t';
		internal int WorksheetNumber { get; set; } = 1;

		/// <summary>인코딩 객체까지 복사해 작업에 사용할 독립된 변환 옵션 구성</summary>
		internal TextConversionOptions CreateSnapshot()
		{
			return new TextConversionOptions
			{
				InputEncoding = InputEncoding == null ? null : StrictEncoding(InputEncoding),
				OutputEncoding = OutputEncoding == null ? null : StrictEncoding(OutputEncoding),
				DetectInputBom = DetectInputBom, TextDelimiter = TextDelimiter, WorksheetNumber = WorksheetNumber
			};
		}

		/// <summary>호출자가 전달한 인코딩을 변경하지 않고 잘못된 문자의 조용한 대체를 방지</summary>
		internal static Encoding StrictEncoding(Encoding encoding)
		{
			Encoding copy = (Encoding)encoding.Clone();
			copy.DecoderFallback = DecoderFallback.ExceptionFallback;
			copy.EncoderFallback = EncoderFallback.ExceptionFallback;
			return copy;
		}
	}
}
