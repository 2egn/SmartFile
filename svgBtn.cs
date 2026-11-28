using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SmartFile
{


	/** SvgBtn
	 * 의도: SVG 파일 경로와 색상을 지정해 재사용할 수 있는 아이콘 버튼(SvgBtn) 클래스 제작.
	 * 사용한 프롬프트 요약 : “SVG 파일 경로를 받는 커스텀 버튼을 만들고, Generic.xaml에서 아이콘을 표시하며 Foreground로 색상을 변경하려면 어떻게 해야 해?”
	 * 진행 형식 : 코드 작성하면서 Generic.xaml에서 아이콘 표시 및 Foreground 색상 변경 방법을 질문하고 답변을 받아 코드에 반영.
	 * 비고 : 이를 구현 하기 위해 SharpVectors.Converters.Wpf 패키지를 설치하여 사용함.
	 *		  Foreground는 opacitymask 사용하여 색상 변경 가능하도록 구현함.
	 */
	public class SvgBtn : Button
	{
		static SvgBtn()
		{
			DefaultStyleKeyProperty.OverrideMetadata(typeof(SvgBtn), new FrameworkPropertyMetadata(typeof(SvgBtn)));
		}

		public static readonly DependencyProperty SvgPathProperty = DependencyProperty.Register(
			nameof(SvgPath),
			typeof(string),
			typeof(SvgBtn),
			new PropertyMetadata(null)
		);

		public string SvgPath
		{
			get => (string)GetValue(SvgPathProperty);
			set => SetValue(SvgPathProperty, value);
		}

		
	}
}
