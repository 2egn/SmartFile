using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SmartFile
{
	/// <summary>필수 입력이 비어 있을 때만 움직이는 그래디언트 테두리 표시</summary>
	public class RequiredInputBorder : Border
	{
		public static readonly DependencyProperty IsMissingProperty = DependencyProperty.Register(
			nameof(IsMissing), typeof(bool), typeof(RequiredInputBorder), new PropertyMetadata(false, IsMissingChanged));
		private TranslateTransform gradientTransform;
		public bool IsMissing
		{
			get { return (bool)GetValue(IsMissingProperty); }
			set { SetValue(IsMissingProperty, value); }
		}

		/// <summary>테두리 기본값과 표시 상태에 따른 강조 이벤트 연결</summary>
		public RequiredInputBorder()
		{
			BorderThickness = new Thickness(1);
			CornerRadius = new CornerRadius(4);
			BorderBrush = Brushes.Transparent;
			Loaded += (sender, e) => updateHighlight();
			Unloaded += (sender, e) => StopHighlight();
			IsVisibleChanged += (sender, e) => updateHighlight();
			IsEnabledChanged += (sender, e) => updateHighlight();
		}

		/// <summary>필수 입력 누락 여부가 바뀌면 테두리 강조 갱신</summary>
		private static void IsMissingChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
			=> ((RequiredInputBorder)sender).updateHighlight();

		/// <summary>필수 입력이 비어 있고 조작 가능한 상태에서만 강조 애니메이션 실행</summary>
		private void updateHighlight()
		{
			if (!IsMissing || !IsLoaded || !IsVisible || !IsEnabled) { StopHighlight(); return; }
			if (gradientTransform != null) return;
			gradientTransform = new TranslateTransform();
			var brush = new LinearGradientBrush()
			{
				StartPoint = new Point(0, 0), EndPoint = new Point(1, 1),
				SpreadMethod = GradientSpreadMethod.Reflect, RelativeTransform = gradientTransform
			};
			// 채도 높은 청록/하늘색 계열로 일관되게 강조
			brush.GradientStops.Add(new GradientStop(Color.FromRgb(0, 210, 200), 0));
			brush.GradientStops.Add(new GradientStop(Color.FromRgb(0, 185, 240), 0.33));
			brush.GradientStops.Add(new GradientStop(Color.FromRgb(0, 145, 225), 0.66));
			brush.GradientStops.Add(new GradientStop(Color.FromRgb(0, 210, 200), 1));
			BorderBrush = brush;
			gradientTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation()
			{
				From = -1, To = 1, Duration = TimeSpan.FromSeconds(4), RepeatBehavior = RepeatBehavior.Forever
			});
		}

		/// <summary>강조 애니메이션을 중지하고 투명 테두리로 복원</summary>
		private void StopHighlight()
		{
			gradientTransform?.BeginAnimation(TranslateTransform.XProperty, null);
			gradientTransform = null;
			BorderBrush = Brushes.Transparent;
		}
	}
}
