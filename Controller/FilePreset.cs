using System;
using System.Text;
using System.Xml.Serialization;

namespace SmartFile.Controller
{
	public enum FilePresetKind { Convert, Zip, Jpeg }

	/// <summary>프리셋 설정을 위한 클래스, 하단의 프로퍼티들을 XML 파일로 저장/불러오기 시키는 클래스</summary>
	public class FilePreset
	{
		public Guid Id { get; set; } = Guid.NewGuid(); //프리셋 구분 ID
		public string Name { get; set; }
		public FilePresetKind Kind { get; set; } // 파일 프리셋 종류
		public string InputExtension { get; set; }
		public string OutputExtension { get; set; }
		public string OutputDirectory { get; set; }
		public int TextDelimiter { get; set; } = '\t';
		public int WorksheetNumber { get; set; } = 1;
		public int InputCodePage { get; set; }
		public int OutputCodePage { get; set; } = 65001;
		public bool OutputBom { get; set; } = true;
		public bool DetectInputBom { get; set; } = true;
		public int Quality { get; set; } = 75;
		public bool KeepOriginal { get; set; } = true;
		public string ArchiveName { get; set; } = "압축파일.zip";

		[XmlIgnore]
		public string Summary => Kind == FilePresetKind.Convert ? "." + InputExtension + " → ." + OutputExtension
			: Kind == FilePresetKind.Zip ? "ZIP으로 묶기" : "JPEG 품질 " + Quality + " · " + (KeepOriginal ? "원본 보관" : "원본 삭제");

		/// <summary>현재 프리셋 설정을 별도 객체로 복사</summary>
		internal FilePreset CreateSnapshot() => (FilePreset)MemberwiseClone();

		/// <summary>프리셋의 인코딩, 구분자, 시트 설정을 변환 옵션으로 구성</summary>
		internal TextConversionOptions CreateTextOptions()
		{
			Encoding output = OutputCodePage == 65001 ? new UTF8Encoding(OutputBom, true)
				: OutputCodePage == 1200 || OutputCodePage == 1201 ? new UnicodeEncoding(OutputCodePage == 1201, OutputBom, true)
				: OutputCodePage == 12000 || OutputCodePage == 12001 ? new UTF32Encoding(OutputCodePage == 12001, OutputBom, true)
				: Encoding.GetEncoding(OutputCodePage);
			return new TextConversionOptions
			{
				InputEncoding = InputCodePage == 0 ? null : Encoding.GetEncoding(InputCodePage),
				OutputEncoding = output, DetectInputBom = DetectInputBom,
				TextDelimiter = (char)TextDelimiter, WorksheetNumber = WorksheetNumber
			};
		}
	}
}
