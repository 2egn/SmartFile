using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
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
using Microsoft.Win32;

namespace SmartFile.Views
{
	/// <summary>
	/// 기본 홈 화면의 코드 비하인드 영역
	/// </summary>
	public partial class Home : UserControl
	{
		public Home()
		{
			InitializeComponent();
			
		}

		internal event EventHandler<List<FileItem>> FileProcessRequest;
		internal Func<IReadOnlyList<FileItem>> ReadFileRequest;
		private List<FileItem> tempFiles = new List<FileItem>();
		private IReadOnlyList<FileItem> fileItems;
		private void FileBtn_Click(object sender, RoutedEventArgs e)
		{
			try
			{
				OpenFileDialog openFileDialog = new OpenFileDialog
				{
					Multiselect = true,
					Filter = "모든 파일 (*.*)|*.*",

				};
				if (openFileDialog.ShowDialog() == true)
				{
					string[] selectedFiles = openFileDialog.FileNames;
					foreach (string filePath in selectedFiles)
					{
						tempFiles.Add(new FileItem(filePath));
					}
					FileProcessRequest.Invoke(this, tempFiles); //파일 저장하는 이벤트 호출
					tempFiles.Clear();
				}
				else{
					throw new Exception("tempFiles.Append 부분 오류");				
				}

				updateList();

			}catch(Exception ex){
				MessageBox.Show($"파일 처리 중 오류가 발생했습니다.\n{ex.Message}");
			}
		}

		private void HomeView_Initialized(object sender, EventArgs e)
		{
			updateList();
		}


		internal void updateList(){ //파일리스트 받아오는 대리자 호출
			try{ 
				if (ReadFileRequest == null) throw new NullReferenceException();

				fileItems = ReadFileRequest.Invoke();


			}catch(NullReferenceException nex){
				Console.WriteLine(nex);
				fileItems = null;
			}finally{
				if ((fileItems is null) || (fileItems.Count==0)) //아직 파일 없으면
				{
					this.fileListGrid.Visibility = Visibility.Hidden;
				}else{
					this.fileListGrid.Visibility = Visibility.Visible;
				}
			}
			
		}
	}
}
