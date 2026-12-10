using System;
using System.Windows.Data;
using Humanizer;


namespace SmartFile.Controller
{
	/// <summary>
	/// 문자열의 형식을 포매팅 해주는 Humanizer 라이브러리를 사용해서 만든 컨버터 바인딩용 클래스
	/// 이 클래스 내에 다른 형식도 포함해야할지, 아니면 독립적으로 만들어야 할 지 고민중
	/// </summary>
	internal class FormatConverter : IValueConverter
	{
		/// <summary>파일 크기를 Humanizer로 포매팅. 크기 값이 아니면 그대로 반환</summary>
		public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
		{
			if (value is long longValue)
			{
				return longValue.Bytes().Humanize("0.##"); // 비트 -> 바이트 변환 후 Humanizer 라이브러리로 포맷팅
			}
			return value;
		}

		/// <summary>표시 문자열을 원본 값으로 되돌리는 역변환은 사용하지 않음</summary>
		public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
		{
			return Binding.DoNothing; // 필요없지만 인터페이스 구현을 진행해야해서 Binding.DoNothing을 반환처리
		}
	}
}
