using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartFile.Controller;

namespace SmartFile.Views
{
	/// <summary>저장된 설정의 선택/삭제/적용 요청. 실제 파일 처리는 변환·압축 화면에서 시작</summary>
	public partial class Preset : UserControl
	{
		internal Func<IReadOnlyList<FilePreset>> ReadPresets;
		internal Func<string> ReadError;
		internal Func<FileController.FileProcessState> FileStateGetter;
		internal event EventHandler<FilePreset> ApplyRequest;
		internal event EventHandler<FilePreset> DeleteRequest;
		internal event EventHandler ReloadRequest;
		/// <summary>프리셋 목록 화면 초기화</summary>
		public Preset() => InitializeComponent();
		/// <summary>화면이 표시될 때 최신 프리셋 목록 조회</summary>
		private void UserControl_Loaded(object sender, RoutedEventArgs e) => Refresh();

		/// <summary>프리셋 목록과 오류 안내를 갱신하고 기존 선택은 ID로 유지</summary>
		internal void Refresh()
		{
			Guid? selectedId = (PresetList.SelectedItem as FilePreset)?.Id;
			var items = ReadPresets?.Invoke() ?? new List<FilePreset>();
			PresetList.ItemsSource = items;
			PresetList.SelectedItem = items.FirstOrDefault(x => x.Id == selectedId);
			EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
			StatusText.Text = ReadError?.Invoke() ?? "";
			updateState();
		}

		/// <summary>작업 상태, 선택 여부와 읽기 오류에 따라 버튼 활성화</summary>
		internal void updateState()
		{
			bool processing = FileStateGetter?.Invoke() == FileController.FileProcessState.Processing;
			bool selected = PresetList.SelectedItem is FilePreset;
			ApplyBtn.IsEnabled = !processing && selected && string.IsNullOrEmpty(ReadError?.Invoke());
			DeleteBtn.IsEnabled = ApplyBtn.IsEnabled;
			ReloadBtn.IsEnabled = !processing;
		}

		/// <summary>선택한 프리셋의 상세 설정과 사용 안내 표시</summary>
		private void PresetList_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			var preset = PresetList.SelectedItem as FilePreset;
			DetailsText.Text = preset == null ? "프리셋을 선택해주세요" : preset.Summary + "\n저장 폴더: " + preset.OutputDirectory
				+ (preset.Kind == FilePresetKind.Convert && (preset.InputExtension == "txt" || preset.OutputExtension == "txt") ? "\nTXT 구분자: " + (preset.TextDelimiter == '\t' ? "탭" : ((char)preset.TextDelimiter).ToString()) : "")
				+ (preset.Kind == FilePresetKind.Convert && preset.InputExtension == "xlsx" ? "\n시트 번호: " + preset.WorksheetNumber : "")
				+ (preset.Kind == FilePresetKind.Zip ? "\nZIP 이름: " + preset.ArchiveName : "")
				+ "\n\n설정 적용 후 해당 화면에서 확인하고 시작해주세요.";
			if (ApplyBtn != null) updateState();
		}
		/// <summary>선택한 프리셋을 복사해 MainWindow에 적용 요청</summary>
		private void ApplyBtn_Click(object sender, RoutedEventArgs e)
		{
			updateState(); if (ApplyBtn.IsEnabled && PresetList.SelectedItem is FilePreset item) ApplyRequest?.Invoke(this, item.CreateSnapshot());
		}
		/// <summary>선택한 프리셋의 삭제를 MainWindow에 요청</summary>
		private void DeleteBtn_Click(object sender, RoutedEventArgs e)
		{
			updateState(); if (DeleteBtn.IsEnabled && PresetList.SelectedItem is FilePreset item) DeleteRequest?.Invoke(this, item.CreateSnapshot());
		}
		/// <summary>저장 파일에서 프리셋 목록을 다시 읽도록 요청</summary>
		private void ReloadBtn_Click(object sender, RoutedEventArgs e) => ReloadRequest?.Invoke(this, EventArgs.Empty);
	}
}
