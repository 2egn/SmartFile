using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Web.Configuration;
using System.Windows;
using System.Windows.Controls;
using SmartFile.Controller;

namespace SmartFile.Views
{
	/// <summary>
	/// Convert.xaml에 대한 상호 작용 논리
	/// </summary>
	public partial class Convert : UserControl
	{

		private List<FileItem> files;
		ConversionFormats formats = new ConversionFormats();
		Func<IReadOnlyList<FileItem>> _readFiles; // 파일 가져오는 프로퍼티를 매개변수 통해 전달받음
		internal Convert(Func<IReadOnlyList<FileItem>> rf)
		{
			InitializeComponent();
			_readFiles = rf;
		}


		private void UserControl_Loaded(object sender, RoutedEventArgs e)
		{
			files = _readFiles().ToList();
			var mainWindow = Window.GetWindow(this) as MainWindow;
			// 파일의 확장자 기준으로 그룹화, 딕셔너리화 | where - ConversionFormats의 딕셔너리에 있는 확장자만(현재 지원하는 확장자만) 반환
			// [ 키 : 확장자명, 값 : 해당 확장자를 가진 파일 개수 ]
			Dictionary<string, int> inputList = files.GroupBy(x => x.FileExtension).Where(x => formats[x.Key].Length > 0).ToDictionary(g => g.Key, g => g.Count());
			comboBoxGrid.Visibility = Visibility.Collapsed; contentGrid.Visibility = Visibility.Collapsed; ButtonGrid.Visibility = Visibility.Collapsed;
			StartConvertBtn.IsEnabled = false;
			WarningLabel.Visibility = Visibility.Visible;

			if (files.Count==0){ // 현재 처리 목록에 파일 없을 때
				WarningLabel.Text = "먼저 홈에서 파일을 추가해주세요";
				return;
			}else if(inputList.Count==0){ // 지원하는 확장자가 파일 목록에 하나도 없을 때
				WarningLabel.Text = "지원하는 확장자를 가진" +
									"\n파일이 없습니다";
				return;
			}
			WarningLabel.Visibility = Visibility.Collapsed;
			contentGrid.Visibility = Visibility.Visible; comboBoxGrid.Visibility = Visibility.Visible; ButtonGrid.Visibility = Visibility.Visible;
			IptTypeBox.SelectedValuePath = "Key"; // 콤보박스의 선택된 값을 딕셔너리의 '키' 값으로 지정
			IptTypeBox.ItemsSource = inputList;
			FileListExtensionLabel.Content = "입력 형식을 지정해주세요";
		}
		///<summary> 입력 자료형 선택 </summary>
		private void IptTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			FileListbox.ItemsSource = null;
			OutTypeBox.ItemsSource = null;
			if (IptTypeBox.SelectedValue is string ext) // 선언 패턴(declaration pattern), 선택된 값이 문자열이라면, ext로 전달
			{
				FileListExtensionLabel.Content = "."+ext;
				FileListbox.ItemsSource = files.Where(f => f.FileExtension == ext).ToList(); //리스트에 현재 선택된 확장자의 파일 목록 반환
				FileListbox.DisplayMemberPath = "FileName";
				OutTypeBox.ItemsSource = formats[ext];
				OutTypeBox.IsEnabled = true;
			}
			else // 유효하지 않은 입력
			{
				FileListExtensionLabel.Content = "입력 형식을 지정해주세요";
				OutTypeBox.IsEnabled = false;
			}
		}

		private void OutTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (OutTypeBox.SelectedValue is string ext){
				StartConvertBtn.IsEnabled = true;
			}else{
				StartConvertBtn.IsEnabled = false;
			}
		}
	}
}
