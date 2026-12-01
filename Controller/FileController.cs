using System.Collections.Generic;
using System.Linq;

namespace SmartFile.Controller
{
	/// <summary>
	/// 프로세스 파일 종합적 관리 클래스
	/// </summary>
	internal class FileController
	{
		/// <summary>
		/// 현재 프로세스에서 관리되는 <see cref="FileItem"/>를 담는 딕셔너리
		/// </summary>
		/// <remarks>
		/// <para>키 : 파일의 <b>절대 경로</b> 문자열</para>
		/// <para>값 : <see cref="FileItem"/>객체</para> 
		/// </remarks>
		private readonly Dictionary<string, FileItem> files = new Dictionary<string, FileItem>();

		/// <summary>
		/// <see cref="files"/>를 기반으로, 해당 딕셔너리의 스냅샷을 읽기 전용 컬렉션으로 제공하는 프로퍼티
		/// </summary>
		public IReadOnlyList<FileItem> Files => files.Values.ToList(); 
		
		/// <summary>
		/// 현재 프로세스의 FileItem들을 종합적으로 모아, 관리하는 클래스
		/// </summary>
		/// <param name="newFiles">이번 batch에 추가 되는 파일들</param>
		internal void AppendFile(List<FileItem> newFiles){
			foreach (var file in newFiles)
			{
				files[file.FilePath] = file;
			}
		}

		/// <summary>
		/// 받은 <see cref="FileItem"/>`을 <see cref="FileController"/>에서 제거하는 메서드
		/// </summary>
		/// <param name="file">제거 할 <see cref="FileItem"/> 객체</param>
		internal void DeleteFile(FileItem file)
		{
			if (files.ContainsKey(file.FilePath)) // 파일 존재 여부 한번 확인
			{
				files.Remove(file.FilePath);
			}
		}

		/// <summary>
		/// 받은 <see cref="FileItem"/>`을 <see cref="FileController"/>에서 제거하는 메서드
		/// <para><em>파일 경로 기반 오버로딩이긴 한데, 쓸 진 모르겠는데 일단 구현</em></para>
		/// </summary>
		/// <param name="filepath">제거 할 파일의 경로의 <see cref="string"/></param>
		internal void DeleteFile(string filepath)
		{
			if (files.ContainsKey(filepath)) // 파일 존재 여부 한번 확인
			{
				files.Remove(filepath);
			}
		}
	}
}
