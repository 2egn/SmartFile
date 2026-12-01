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
		public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
		{
			if (value is long longValue)
			{
				return ((long)value).Bytes().Humanize("0.##"); // 비트 -> 바이트 변환 후 Humanizer 라이브러리로 포맷팅
			}
			return value;
		}

		public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
		{
			return Binding.DoNothing; // 필요없음
		}
	}
}
