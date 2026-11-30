using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartFile
{
	/// <summary>
	/// 프로세스 파일 종합적 관리 클래스
	/// </summary>
	internal class FileController
	{
		private readonly List<FileItem> files = new List<FileItem>();
		public IReadOnlyList<FileItem> Files => files; //다른 클래스들은 읽기만 가능한 컬렉션 제공(수정은 이 클래스에서만)
		
		/// <summary>
		/// 현재 프로세스의 FileItem들을 종합적으로 모아, 관리하는 클래스
		/// </summary>
		/// <param name="newFiles">이번 batch에 추가 되는 파일들</param>
		internal void AppendFile(List<FileItem> newFiles){
			files.AddRange(newFiles);
		}
	}
}
