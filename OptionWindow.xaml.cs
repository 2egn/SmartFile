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
using System.Windows.Shapes;

namespace SmartFile
{
	/// <summary>
	/// OptionWindow.xaml에 대한 상호 작용 논리
	/// </summary>
	public partial class OptionWindow : Window
	{
		/// <summary>파일 처리 방식 선택 창 초기화</summary>
		public OptionWindow() => InitializeComponent();

		internal OptionResult Result { get; private set; } = OptionResult.Cancel;

		internal enum OptionResult
		{
				Convert, Compress, Cancel
		}
		/// <summary>작업 선택을 취소하고 창 닫기</summary>
		private void CloseBtn_Click(object sender, RoutedEventArgs e) => this.Close();

		/// <summary>파일 변환을 선택 결과로 지정하고 창 닫기</summary>
		private void ConvertBtn_Click(object sender, RoutedEventArgs e)
		{
			Result = OptionResult.Convert;
			this.Close();
		}

		/// <summary>파일 압축을 선택 결과로 지정하고 창 닫기</summary>
		private void CompressBtn_Click(object sender, RoutedEventArgs e)
		{
			Result = OptionResult.Compress;
			this.Close();
		}
	}
}
