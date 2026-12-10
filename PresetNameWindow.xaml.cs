using System.Windows;

namespace SmartFile
{
	/// <summary>프리셋을 저장할 이름을 입력받는 창</summary>
	public partial class PresetNameWindow : Window
	{
		internal string PresetName => NameBox.Text.Trim();
		/// <summary>기본 이름을 표시하고 입력란에 포커스와 전체 선택 설정</summary>
		internal PresetNameWindow(string initialName)
		{
			InitializeComponent(); NameBox.Text = initialName;
			Loaded += (sender, e) => { NameBox.Focus(); NameBox.SelectAll(); };
		}
		/// <summary>이름 입력 여부를 확인하고 입력한 이름 사용 승인</summary>
		private void SaveBtn_Click(object sender, RoutedEventArgs e)
		{
			if (PresetName.Length == 0) { ErrorText.Text = "프리셋 이름을 입력해주세요."; return; }
			DialogResult = true;
		}
	}
}
