using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SmartFile.Controller;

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
		Humanizer.Bytes.ByteSize f = new Humanizer.Bytes.ByteSize(1024);
		internal event EventHandler<List<FileItem>> FileProcessRequest; //파일 저장하는 이벤트
		internal event EventHandler<FileItem> DeleteFileRequest; // FileItem 삭제하는 이벤트
		internal Func<IReadOnlyList<FileItem>> ReadFileRequest; // FileController에서 파일 읽어오는 대리자
		private List<FileItem> tempFiles = new List<FileItem>();
		private IReadOnlyList<FileItem> fileItems; // 이 View에서 사용되는 파일 리스트 컬렉션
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
					FileProcessRequest.Invoke(this, tempFiles); 
					tempFiles.Clear();
				}
				else{
					throw new Exception("tempFiles.Append 부분 오류");				
				}

				updateView();

			}catch(Exception ex){
				MessageBox.Show($"파일 처리 중 오류가 발생했습니다.\n{ex.Message}");
			}
		}

		private void HomeView_Initialized(object sender, EventArgs e)
		{
		}


		internal void updateView(){ //파일리스트 받아오는 대리자 호출
			try{ 
				if (ReadFileRequest == null) throw new NullReferenceException();
				fileItems = ReadFileRequest.Invoke();


			}catch(NullReferenceException nex){
				Console.WriteLine(nex); //파일 읽기 대리자 오류 발생 혹은 파일 리스트 null일 때 발생
				fileItems = null;
				
			}finally{
				if ((fileItems is null) || (fileItems.Count==0))
				{ //아직 파일 없으면
					this.fileDropContainer.Visibility = Visibility.Visible;
					this.fileListContainer.Visibility = Visibility.Hidden;
				}else
				{ //파일 있으면
					this.fileDropContainer.Visibility = Visibility.Hidden;
					this.fileListContainer.Visibility = Visibility.Visible;
					fileListItemsControl.ItemsSource = fileItems;
				}
			}
			
		}

		private void Button_Click(object sender, RoutedEventArgs e)
		{
			FileItem temp = (sender as Button).DataContext as FileItem;
			Dispatcher.Invoke(() =>
			{
				DeleteFileRequest.Invoke(this, temp);
			});
			// 파일 삭제 후 뷰 업데이트
			updateView();

		}
	}
}
