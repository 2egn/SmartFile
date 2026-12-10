using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartFile.Controller;
using Forms = System.Windows.Forms;

namespace SmartFile.Views
{
	/// <summary>압축 방식과 옵션 선택. 미리보기/저장 실행은 MainWindow에 요청</summary>
	public partial class Compress : UserControl
	{
		private List<FileItem> files = new List<FileItem>();
		private string outputDirectory;
		internal event EventHandler<FilePreset> PresetSaveRequest;
		private readonly Func<IReadOnlyList<FileItem>> _readFiles;
		internal Func<FileController.FileProcessState> FileStateGetter;
		internal event EventHandler<(IReadOnlyList<FileItem> files, CompressionMode mode, int quality, string archiveName, string outputDirectory, bool keepOriginal)> CompressRequest;
		/// <summary>파일 목록 조회 대리자를 연결하고 기본 압축 설정 적용</summary>
		internal Compress(Func<IReadOnlyList<FileItem>> rf)
		{
			_readFiles = rf;
			InitializeComponent();
			ApplySettings();
		}

		/// <summary>화면 이동 때는 사용자가 지정한 옵션을 유지. 앱 시작/설정 저장 때만 기본값 적용</summary>
		internal void ApplySettings()
		{
			var settings = Properties.Settings.Default;
			QualitySlider.Value = Math.Max(1, Math.Min(100, settings.ImageCompressionQuality));
			KeepOriginalCheckBox.IsChecked = settings.KeepOriginalFiles;
			SetOutputDirectory(settings.DefaultOutputDirectory);
		}

		/// <summary>작업 중이 아니면 최신 파일 목록을 받아 화면 갱신</summary>
		private void UserControl_Loaded(object sender, RoutedEventArgs e)
		{
			if (FileStateGetter?.Invoke() != FileController.FileProcessState.Processing) files = _readFiles().ToList();
			updateView();
		}

		/// <summary>ZIP은 전체 파일, JPEG 압축은 JPG/JPEG 파일만 반환</summary>
		private List<FileItem> SelectedFiles() => ModeBox.SelectedIndex == 0 ? files.ToList()
			: files.Where(x => string.Equals(x.FileExtension, "jpg", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(x.FileExtension, "jpeg", StringComparison.OrdinalIgnoreCase)).ToList();

		/// <summary>클릭한 파일을 상세정보 패널에 표시</summary>
		private void FileRow_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
		{
			if (sender is FrameworkElement row && row.DataContext is FileItem file) DetailsHost.SelectFile(file);
		}

		/// <summary>압축 방식 변경에 맞춰 대상 목록과 옵션 화면 갱신</summary>
		private void ModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (StartCompressBtn == null) return; // XAML 초기화 중 발생하는 선택 이벤트
			updateView();
		}

		/// <summary>선택한 JPEG 압축 품질을 숫자로 표시</summary>
		private void QualitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
		{
			if (QualityText != null) QualityText.Text = ((int)e.NewValue).ToString();
		}

		/// <summary>ZIP 이름 변경 시 시작 가능한 상태인지 다시 검사</summary>
		private void ArchiveNameBox_TextChanged(object sender, TextChangedEventArgs e)
		{
			if (StartCompressBtn != null) updateState();
		}

		/// <summary>압축 방식에 맞는 옵션, 대상 목록과 파일 개수 표시</summary>
		internal void updateView()
		{
			bool zip = ModeBox.SelectedIndex == 0;
			WarningText.Visibility = files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
			ContentGrid.Visibility = files.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
			ZipOptionsGrid.Visibility = zip ? Visibility.Visible : Visibility.Collapsed;
			ImageOptionsGrid.Visibility = zip ? Visibility.Collapsed : Visibility.Visible;
			ModeDescriptionText.Text = zip ? "선택한 파일을 하나의 ZIP으로 묶습니다. 비교 창에서 실제 용량을 확인할 수 있습니다."
				: "JPG/JPEG만 처리합니다. 다른 형식은 제외하며, 용량이 줄지 않으면 원본 품질로 저장합니다.";
			var selected = SelectedFiles();
			FileItemsControl.ItemsSource = selected;
			DetailsHost.SetFiles(selected);
			FileCountText.Text = "대상 " + selected.Count + "개" + (!zip && selected.Count != files.Count ? " · 지원하지 않는 형식 " + (files.Count - selected.Count) + "개 제외" : "");
			updateState();
		}

		/// <summary>실행 상태와 필수 입력에 따라 컨트롤 활성화 및 강조 갱신</summary>
		internal void updateState()
		{
			bool processing = FileStateGetter?.Invoke() == FileController.FileProcessState.Processing;
			ModeBox.IsEnabled = !processing;
			QualitySlider.IsEnabled = !processing;
			KeepOriginalCheckBox.IsEnabled = !processing;
			ArchiveNameBox.IsEnabled = !processing;
			SelectFolderBtn.IsEnabled = !processing;
			string name = ArchiveNameBox.Text.Trim();
			bool validName = !string.IsNullOrWhiteSpace(name) && name != "." && name != ".." && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
			bool hasTargets = SelectedFiles().Count > 0;
			ArchiveNameBorder.IsMissing = !processing && hasTargets && ModeBox.SelectedIndex == 0 && !validName;
			OutputFolderBorder.IsMissing = !processing && hasTargets && !Directory.Exists(outputDirectory);
			StartCompressBtn.IsEnabled = !processing && hasTargets && Directory.Exists(outputDirectory)
				&& (ModeBox.SelectedIndex != 0 || validName);
			SavePresetBtn.IsEnabled = StartCompressBtn.IsEnabled;
		}

		/// <summary>압축 결과를 저장할 폴더 선택</summary>
		private void SelectFolderBtn_Click(object sender, RoutedEventArgs e)
		{
			using (var dialog = new Forms.FolderBrowserDialog())
			{
				dialog.Description = "압축한 파일을 저장할 폴더를 선택해주세요.";
				if (Directory.Exists(outputDirectory)) dialog.SelectedPath = outputDirectory;
				if (dialog.ShowDialog() == Forms.DialogResult.OK) SetOutputDirectory(dialog.SelectedPath);
			}
		}

		/// <summary>저장 경로 반영. 화면에는 짧은 경로, 툴팁에는 전체 경로 표시</summary>
		internal void SetOutputDirectory(string path)
		{
			outputDirectory = Directory.Exists(path) ? Path.GetFullPath(path) : null;
			var directory = outputDirectory == null ? null : new DirectoryInfo(outputDirectory);
			OutputDirectoryText.Text = directory == null ? "폴더를 선택해주세요" : directory.Parent == null ? directory.FullName
				: directory.Parent.Name.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar + directory.Name;
			OutputDirectoryText.ToolTip = outputDirectory;
			updateState();
		}

		/// <summary>프리셋의 압축 방식과 옵션을 화면에 적용</summary>
		internal void ApplyPreset(FilePreset preset)
		{
			if (FileStateGetter?.Invoke() == FileController.FileProcessState.Processing) return;
			ModeBox.SelectedIndex = preset.Kind == FilePresetKind.Zip ? 0 : 1;
			QualitySlider.Value = preset.Quality;
			KeepOriginalCheckBox.IsChecked = preset.KeepOriginal;
			ArchiveNameBox.Text = preset.ArchiveName;
			SetOutputDirectory(preset.OutputDirectory);
			PresetNoticeText.Text = "적용: " + preset.Name;
			PresetNoticeText.Visibility = Visibility.Visible;
			updateView();
		}

		/// <summary>현재 압축 옵션을 프리셋으로 구성해 저장 요청</summary>
		private void SavePresetBtn_Click(object sender, RoutedEventArgs e)
		{
			updateState(); if (!SavePresetBtn.IsEnabled) return;
			PresetSaveRequest?.Invoke(this, new FilePreset
			{
				Name = ModeBox.SelectedIndex == 0 ? "ZIP으로 묶기" : "JPEG 품질 " + (int)QualitySlider.Value,
				Kind = ModeBox.SelectedIndex == 0 ? FilePresetKind.Zip : FilePresetKind.Jpeg,
				Quality = (int)QualitySlider.Value, KeepOriginal = KeepOriginalCheckBox.IsChecked != false,
				ArchiveName = ArchiveNameBox.Text.Trim(), OutputDirectory = outputDirectory
			});
		}

		/// <summary>필수 입력 확인 후 대상 스냅샷과 압축 옵션을 MainWindow에 전달</summary>
		private void StartCompressBtn_Click(object sender, RoutedEventArgs e)
		{
			updateState();
			if (!StartCompressBtn.IsEnabled) return;
			var selected = SelectedFiles().Select(x => x.CreateSnapshot()).ToList().AsReadOnly();
			CompressRequest?.Invoke(this, (selected, ModeBox.SelectedIndex == 0 ? CompressionMode.Zip : CompressionMode.Jpeg,
				(int)QualitySlider.Value, ArchiveNameBox.Text.Trim(), outputDirectory, KeepOriginalCheckBox.IsChecked != false));
		}
	}
}
