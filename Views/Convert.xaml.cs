using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Forms = System.Windows.Forms;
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
		internal TextConversionOptions ConversionOptions { get; private set; } = new TextConversionOptions();
		private FilePreset pendingPreset;
		private bool restoringInput;
		internal event EventHandler<FilePreset> PresetSaveRequest;
		private string outputDirectory; // 시작 전에 선택한 저장 폴더
		internal Func<FileController.FileProcessState> FileStateGetter;
		internal event EventHandler<(IReadOnlyList<FileItem> files, string extension, string outputDirectory)> ImageConvertRequest;
		ConversionFormats formats = new ConversionFormats();
		Func<IReadOnlyList<FileItem>> _readFiles; // 파일 가져오는 프로퍼티를 매개변수 통해 전달받음
		/// <summary>파일 목록 조회 대리자를 연결하고 기본 저장 위치 적용</summary>
		internal Convert(Func<IReadOnlyList<FileItem>> rf)
		{
			InitializeComponent();
			_readFiles = rf;
			ApplySettings();
		}


		/// <summary>앱 시작 또는 설정 저장 시 기본 저장 위치 적용</summary>
		internal void ApplySettings() => SetOutputDirectory(Properties.Settings.Default.DefaultOutputDirectory);

		/// <summary>최신 파일 목록을 읽고 가능한 형식과 이전 선택 또는 프리셋 복원</summary>
		private void UserControl_Loaded(object sender, RoutedEventArgs e)
		{
			if (FileStateGetter?.Invoke() == FileController.FileProcessState.Processing) { updateState(); return; }
			restoringInput = true;
			try
			{
				string previousInput = IptTypeBox.SelectedItem is KeyValuePair<string, int> previous ? previous.Key : null;
				string previousOutput = OutTypeBox.SelectedItem as string;
				files = _readFiles().ToList();
				SavePresetBtn.IsEnabled = false;
				IptTypeBox.ItemsSource = null;
				FileListbox.ItemsSource = null;
				OutTypeBox.ItemsSource = null;
				DetailsHost.SetFiles(null);
				// 파일의 확장자 기준으로 그룹화, 딕셔너리화 | where - ConversionFormats의 딕셔너리에 있는 확장자만(현재 지원하는 확장자만) 반환
				// [ 키 : 확장자명, 값 : 해당 확장자를 가진 파일 개수 ]
				Dictionary<string, int> inputList = files.GroupBy(x => x.FileExtension, StringComparer.OrdinalIgnoreCase).Where(x => formats[x.Key].Length > 0).ToDictionary(g => g.Key, g => g.Count());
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
				IptTypeBox.SelectedIndex = -1;
				OutTypeBox.ItemsSource = null;
				OutTypeBox.IsEnabled = false;
				FileListExtensionLabel.Content = "입력 형식을 지정해주세요";
				if (pendingPreset != null)
				{
					IptTypeBox.SelectedValue = pendingPreset.InputExtension;
					if (IptTypeBox.SelectedItem != null)
					{
						OutTypeBox.SelectedItem = pendingPreset.OutputExtension;
						PresetNoticeText.Text = "적용: " + pendingPreset.Name;
						pendingPreset = null;
					}
				}
				else if (previousInput != null)
				{
					IptTypeBox.SelectedValue = previousInput;
					if (IptTypeBox.SelectedItem != null) OutTypeBox.SelectedItem = previousOutput;
				}
				updateState();
			}
			finally { restoringInput = false; }
		}
		///<summary> 입력 자료형 선택 </summary>
		private void IptTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			FileListbox.ItemsSource = null;
			OutTypeBox.ItemsSource = null;
			if (IptTypeBox.SelectedItem is KeyValuePair<string, int> selected) // 선택 변경 중에도 확정된 항목에서 키를 가져옴
			{
				string ext = selected.Key;
				if (!restoringInput && pendingPreset != null)
				{
					pendingPreset = null;
					PresetNoticeText.Text = "현재 선택한 형식으로 프리셋 설정을 수정했습니다.";
				}
				var selectedFiles = files.Where(f => string.Equals(f.FileExtension, ext, StringComparison.OrdinalIgnoreCase)).ToList();
				DetailsHost.SetFiles(selectedFiles);
				FileListExtensionLabel.Content = "."+ext;
				FileListbox.ItemsSource = selectedFiles; //리스트에 현재 선택된 확장자의 파일 목록 반환
				FileListbox.DisplayMemberPath = "FileName";
				FileListbox.SelectedItem = DetailsHost.SelectedFile;
				OutTypeBox.ItemsSource = formats[ext];
				OutTypeBox.IsEnabled = true;
			}
			else // 유효하지 않은 입력
			{
				DetailsHost.SetFiles(null);
				FileListExtensionLabel.Content = "입력 형식을 지정해주세요";
				OutTypeBox.IsEnabled = false;
			}
			updateState();
		}

		/// <summary>현재 선택 파일을 상세정보 패널에 반영</summary>
		private void FileListbox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			DetailsHost.SelectFile(FileListbox.SelectedItem as FileItem);
		}

		/// <summary>출력 형식 변경 시 필수 옵션과 시작 가능 여부 갱신</summary>
		private void OutTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => updateState();

		/// <summary>TXT 구분자 선택에 따라 시작 가능 여부 갱신</summary>
		private void TextDelimiterBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => updateState();
		/// <summary>시트 번호 입력값이 바뀌면 필수 입력 상태 검사</summary>
		private void WorksheetNumberBox_TextChanged(object sender, TextChangedEventArgs e)
		{
			if (IsInitialized) updateState();
		}

		/// <summary>저장 폴더는 변환 시작 전에 선택</summary>
		private void SelectFolderBtn_Click(object sender, RoutedEventArgs e)
		{
			using (var dialog = new Forms.FolderBrowserDialog())
			{
				dialog.Description = "변환한 파일을 저장할 폴더를 선택해주세요. 원본 파일은 유지됩니다.";
				if (Directory.Exists(outputDirectory)) dialog.SelectedPath = outputDirectory;
				if (dialog.ShowDialog() != Forms.DialogResult.OK) return; // 취소하면 기존 선택 유지
				SetOutputDirectory(dialog.SelectedPath);
			}
		}

		/// <summary>표시는 부모 폴더/목표 폴더, 툴팁에는 전체 경로</summary>
		internal void SetOutputDirectory(string path)
		{
			outputDirectory = Directory.Exists(path) ? Path.GetFullPath(path) : null;
			if (outputDirectory == null)
			{
				OutputDirectoryText.Text = "폴더를 선택해주세요";
				OutputDirectoryText.ToolTip = null;
			}
			else
			{
				var directory = new DirectoryInfo(outputDirectory);
				OutputDirectoryText.Text = directory.Parent == null ? directory.FullName
					: directory.Parent.Name.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
						+ Path.DirectorySeparatorChar + directory.Name;
				OutputDirectoryText.ToolTip = outputDirectory;
			}
			updateState();
		}

		/// <summary>입력 형식, 출력 형식, 저장 폴더가 모두 준비되어야 시작 가능</summary>
		internal void updateState()
		{
			bool processing = FileStateGetter?.Invoke() == FileController.FileProcessState.Processing;
			IptTypeBox.IsEnabled = !processing;
			OutTypeBox.IsEnabled = !processing && IptTypeBox.SelectedItem is KeyValuePair<string, int>;
			SelectFolderBtn.IsEnabled = !processing;
			// 선택 가능한 필수 항목만 강조. 입력 형식 선택 전에는 출력 형식을 재촉하지 않음
			bool hasInputs = IptTypeBox.HasItems;
			string inputExtension = IptTypeBox.SelectedItem is KeyValuePair<string, int> selected ? selected.Key : null;
			bool needsDelimiter = string.Equals(inputExtension, "txt", StringComparison.OrdinalIgnoreCase) || (OutTypeBox.SelectedItem as string) == "txt";
			bool needsSheet = string.Equals(inputExtension, "xlsx", StringComparison.OrdinalIgnoreCase);
			TextOptionsPanel.Visibility = needsDelimiter || needsSheet ? Visibility.Visible : Visibility.Collapsed;
			TextDelimiterPanel.Visibility = needsDelimiter ? Visibility.Visible : Visibility.Collapsed;
			WorksheetPanel.Visibility = needsSheet ? Visibility.Visible : Visibility.Collapsed;
			TableExportNote.Visibility = needsSheet ? Visibility.Visible : Visibility.Collapsed;
			TextDelimiterBox.IsEnabled = !processing;
			WorksheetNumberBox.IsEnabled = !processing;
			bool validDelimiter = !needsDelimiter || TextDelimiterBox.SelectedItem is ComboBoxItem;
			bool validSheet = !needsSheet || (int.TryParse(WorksheetNumberBox.Text, out int number) && number > 0);
			TextDelimiterBorder.IsMissing = !processing && needsDelimiter && !validDelimiter;
			WorksheetBorder.IsMissing = !processing && needsSheet && !validSheet;
			InputTypeBorder.IsMissing = !processing && hasInputs && IptTypeBox.SelectedItem == null;
			OutputTypeBorder.IsMissing = !processing && OutTypeBox.IsEnabled && OutTypeBox.SelectedItem == null;
			OutputFolderBorder.IsMissing = !processing && hasInputs && !Directory.Exists(outputDirectory);
			StartConvertBtn.IsEnabled = !processing && IptTypeBox.SelectedItem is KeyValuePair<string, int>
				&& OutTypeBox.SelectedItem is string && Directory.Exists(outputDirectory) && validDelimiter && validSheet;
			SavePresetBtn.IsEnabled = StartConvertBtn.IsEnabled;
		}

		/// <summary>실제 실행과 결과 표시는 MainWindow를 통해 Result 화면으로 전달</summary>
		private void StartConvertBtn_Click(object sender, RoutedEventArgs e)
		{
			if (!StartConvertBtn.IsEnabled || !(IptTypeBox.SelectedItem is KeyValuePair<string, int> input)
				|| !(OutTypeBox.SelectedItem is string outputExtension)) return;
			if (!Directory.Exists(outputDirectory))
			{
				updateState();
				MessageBox.Show("저장 폴더를 찾을 수 없습니다. 폴더를 다시 선택해주세요.");
				return;
			}
			var selectedFiles = files.Where(f => string.Equals(f.FileExtension, input.Key, StringComparison.OrdinalIgnoreCase))
				.Select(f => f.CreateSnapshot()).ToList();
			if (selectedFiles.Count == 0 || !formats[input.Key].Contains(outputExtension)) return;
			ConversionOptions = ReadTextOptions(input.Key);
			ImageConvertRequest?.Invoke(this, (selectedFiles.AsReadOnly(), outputExtension, outputDirectory));
		}

		/// <summary>기존 인코딩 옵션을 유지하면서 현재 구분자와 시트 번호 반영</summary>
		private TextConversionOptions ReadTextOptions(string inputExtension)
		{
			var options = ConversionOptions.CreateSnapshot();
			options.TextDelimiter = GetTextDelimiter();
			options.WorksheetNumber = inputExtension.Equals("xlsx", StringComparison.OrdinalIgnoreCase) && int.TryParse(WorksheetNumberBox.Text, out int number) ? number : 1;
			return options;
		}

		/// <summary>변환 프리셋을 화면에 적용. 대상 형식이 없으면 적용을 대기</summary>
		internal void ApplyPreset(FilePreset preset)
		{
			if (FileStateGetter?.Invoke() == FileController.FileProcessState.Processing) return;
			pendingPreset = preset.CreateSnapshot();
			ConversionOptions = preset.CreateTextOptions();
			SetOutputDirectory(preset.OutputDirectory);
			TextDelimiterBox.SelectedIndex = preset.TextDelimiter == '\t' ? 0 : preset.TextDelimiter == ',' ? 1 : preset.TextDelimiter == ';' ? 2 : 3;
			WorksheetNumberBox.Text = preset.WorksheetNumber.ToString();
			PresetNoticeText.Text = "적용: " + preset.Name + " · 홈에 ." + preset.InputExtension + " 파일을 추가하면 설정을 사용할 수 있습니다.";
			PresetNoticeText.Visibility = Visibility.Visible;
			if (IsLoaded) UserControl_Loaded(this, new RoutedEventArgs());
		}

		/// <summary>현재 변환 형식과 옵션을 프리셋으로 구성해 저장 요청</summary>
		private void SavePresetBtn_Click(object sender, RoutedEventArgs e)
		{
			updateState();
			if (!SavePresetBtn.IsEnabled ||  
			!(IptTypeBox.SelectedItem is KeyValuePair<string, int> input) || 
			!(OutTypeBox.SelectedItem is string output)) return; //유효한 입력인지 확인 + 패턴 매칭으로 넘기기
			var options = ReadTextOptions(input.Key);
			PresetSaveRequest?.Invoke(this, new FilePreset
			{
				Name = input.Key.ToUpperInvariant() + " → " + output.ToUpperInvariant(), Kind = FilePresetKind.Convert,
				InputExtension = input.Key, OutputExtension = output, OutputDirectory = outputDirectory,
				TextDelimiter = options.TextDelimiter, WorksheetNumber = options.WorksheetNumber,
				InputCodePage = options.InputEncoding?.CodePage ?? 0, OutputCodePage = options.OutputEncoding.CodePage,
				OutputBom = options.OutputEncoding.GetPreamble().Length > 0, DetectInputBom = options.DetectInputBom
			});
		}

		/// <summary>콤보박스의 선택값에 해당하는 TXT 구분 문자 반환</summary>
		private char GetTextDelimiter()
		{
			string value = (TextDelimiterBox.SelectedItem as ComboBoxItem)?.Tag as string;
			return value == "comma" ? ',' : value == "semicolon" ? ';' : value == "pipe" ? '|' : '\t';
		}
	}
}
