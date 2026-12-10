using System.IO;

namespace SmartFile.Controller
{
	/// <summary>
	/// 단일 파일 커스텀 클래스
	/// </summary>
	/// <remarks>
	/// <code><see cref="FileExtension"/> = 파일의 확장자</code>
	/// <code><see cref="FileSize"/> = 파일의 크기</code>
	/// </remarks>
	internal class FileItem
	{
		/// <summary>전달받은 경로의 파일 정보를 읽어 객체 생성</summary>
		public FileItem(string path)
		{
			UpdateFile(path);
		}

		/// <summary><code><see cref="FilePath"/> = 파일의 절대 경로 </code></summary>
		public string FilePath { get; private set; }
		/// <summary><code><see cref="FileName"/> = 파일의 이름</code></summary>
		public string FileName { get; private set; }
		/// <summary><code><see cref="FileExtension"/> = 파일의 확장자</code></summary>
		public string FileExtension { get; private set; }
		/// <summary><code><see cref="FileSize"/> = 파일의 크기</code></summary>
		public long FileSize { get; private set; }

		/// <summary>파일을 다시 읽지 않고 현재 메타데이터를 별도 객체로 복사</summary>
		internal FileItem CreateSnapshot()
		{
			// 현재 필드는 문자열과 값 형식뿐이므로 얕은 복사로 독립된 스냅샷이 됨
			return (FileItem)MemberwiseClone();
		}

		/// <summary>파일 정보를 다시 읽고 경로, 이름, 확장자, 크기 갱신</summary>
		public void UpdateFile(string path)
		{
			var info = new FileInfo(path);
			string fullPath = info.FullName;
			string name = info.Name;
			string extension = info.Extension.TrimStart('.').ToLowerInvariant(); //확장자 문자열 정규화
			long size = info.Length;

			FilePath = fullPath;
			FileName = name;
			FileExtension = extension;
			FileSize = size;
		}
	}
}
