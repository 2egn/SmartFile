using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartFile.Controller
{
	/// <summary>입력 확장자별 지원하는 출력 형식 관리</summary>
	public class ConversionFormats
	{
		private readonly Dictionary<string, string[]> dict = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
		{
			// 이미지
			{"png", new[] {"jpg", "bmp", "webp"} },
			{"jpg", new[] {"png", "bmp", "webp"} },
			{"jpeg", new[] {"png", "bmp", "webp"} },
			{"bmp", new[] {"png", "jpg", "webp"} },
			{"webp", new[] {"png", "jpg", "bmp"} },
			// 표 형식 텍스트
			{"csv", new[] {"tsv", "xlsx", "txt"} },
			{"tsv", new[] {"csv", "xlsx", "txt"} },
			{"xlsx", new[] {"csv", "tsv", "txt"} },
			{"txt", new[] {"csv", "tsv", "xlsx"} }
		};
		
		/// <summary>입력으로 지원하는 확장자 목록. 파일 선택과 드롭 검사에서 공통 사용</summary>
		public IReadOnlyCollection<string> InputExtensions => dict.Keys;

		/// <summary>입력 확장자의 출력 형식 목록 반환. 미지원 확장자는 빈 배열 반환</summary>
		public string[] this[string extension]{
			get {
				return dict.TryGetValue(extension, out string[] val) ? val : Array.Empty<string>();
			}
		}
	}
}
