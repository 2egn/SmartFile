using System;
using System.IO;
using System.Windows;
using Forms = System.Windows.Forms;

namespace SmartFile
{
	/// <summary>수정값은 창 안에서만 유지하고 저장 버튼을 눌렀을 때 사용자 설정에 반영</summary>
	public partial class SettingsWindow : Window
	{
		/// <summary>저장된 사용자 설정을 읽어 설정 창의 컨트롤에 표시</summary>
		public SettingsWindow()
		{
			InitializeComponent();
			var settings = Properties.Settings.Default;
			DefaultFolderBox.Text = settings.DefaultOutputDirectory;
			QualitySlider.Value = Math.Max(1, Math.Min(100, settings.ImageCompressionQuality));
			KeepOriginalCheckBox.IsChecked = settings.KeepOriginalFiles;
			ClearHomeCheckBox.IsChecked = settings.ClearHomeAfterSuccess;
		}

		/// <summary>슬라이더에서 선택한 압축 품질을 숫자로 표시</summary>
		private void QualitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
		{
			if (QualityText != null) QualityText.Text = ((int)e.NewValue).ToString();
		}

		/// <summary>기본 저장 폴더를 선택하고 경로 입력란에 반영</summary>
		private void BrowseFolderBtn_Click(object sender, RoutedEventArgs e)
		{
			using (var dialog = new Forms.FolderBrowserDialog())
			{
				dialog.Description = "변환·압축 작업의 기본 저장 폴더를 선택해주세요.";
				if (Directory.Exists(DefaultFolderBox.Text)) dialog.SelectedPath = DefaultFolderBox.Text;
				if (dialog.ShowDialog() == Forms.DialogResult.OK) DefaultFolderBox.Text = dialog.SelectedPath;
			}
		}

		/// <summary>기본 저장 폴더 선택 해제</summary>
		private void ClearFolderBtn_Click(object sender, RoutedEventArgs e) => DefaultFolderBox.Clear();

		/// <summary>복원도 저장 전까지는 실제 설정에 영향을 주지 않음</summary>
		private void RestoreDefaultsBtn_Click(object sender, RoutedEventArgs e)
		{
			DefaultFolderBox.Clear();
			QualitySlider.Value = 75;
			KeepOriginalCheckBox.IsChecked = true;
			ClearHomeCheckBox.IsChecked = true;
			ErrorText.Text = "";
		}

		/// <summary>입력값 검사 후 사용자 설정 저장. 실패하면 기존 설정으로 복원</summary>
		private void SaveBtn_Click(object sender, RoutedEventArgs e)
		{
			string folder = DefaultFolderBox.Text.Trim();
			if (folder.Length > 0 && !Directory.Exists(folder))
			{
				ErrorText.Text = "기본 저장 폴더를 찾을 수 없습니다. 폴더를 다시 선택하거나 해제해주세요.";
				return;
			}
			var settings = Properties.Settings.Default;
			string oldFolder = settings.DefaultOutputDirectory;
			int oldQuality = settings.ImageCompressionQuality;
			bool oldKeepOriginal = settings.KeepOriginalFiles;
			bool oldClearHome = settings.ClearHomeAfterSuccess;
			try
			{
				settings.DefaultOutputDirectory = folder.Length == 0 ? "" : Path.GetFullPath(folder);
				settings.ImageCompressionQuality = (int)QualitySlider.Value;
				settings.KeepOriginalFiles = KeepOriginalCheckBox.IsChecked != false;
				settings.ClearHomeAfterSuccess = ClearHomeCheckBox.IsChecked != false;
				settings.Save();
			}
			catch (Exception ex)
			{
				settings.DefaultOutputDirectory = oldFolder;
				settings.ImageCompressionQuality = oldQuality;
				settings.KeepOriginalFiles = oldKeepOriginal;
				settings.ClearHomeAfterSuccess = oldClearHome;
				ErrorText.Text = "설정을 저장하지 못했습니다: " + ex.Message;
				return;
			}
			DialogResult = true;
		}
	}
}
