using System;
using System.Globalization;
using System.Windows.Data;

namespace SmartFile.Controller
{
	/// <summary>기준 크기 × 비율을 최소/최대 범위 안에서 반환. 매개변수: 비율|최소|최대</summary>
	internal class ResponsiveSizeConverter : IValueConverter
	{
		/// <summary>기준 크기에 비율을 적용하고 최소 및 최대 크기 안에서 반환</summary>
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			if (!(value is double size) || parameter == null) return Binding.DoNothing;
			var parts = parameter.ToString().Split('|');
			if (parts.Length != 3) return Binding.DoNothing;
			double ratio = double.Parse(parts[0], CultureInfo.InvariantCulture);
			double minimum = double.Parse(parts[1], CultureInfo.InvariantCulture);
			double maximum = double.Parse(parts[2], CultureInfo.InvariantCulture);
			return Math.Max(minimum, Math.Min(maximum, size * ratio));
		}

		/// <summary>화면 크기에서 기준값을 구하는 역변환은 사용하지 않음</summary>
		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
	}
}
