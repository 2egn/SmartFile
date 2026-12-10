using System;
using System.Collections.Generic;
using System.Linq;
using SmartFile.Controller;

namespace SmartFile.Controller
{
	/// <summary>프로세스 파일 종합적 관리 클래스</summary>
	internal class FileController
	{
		/// <summary >Idle - 작업 안하는 중 / Processing - 작업 중 </summary>
		public enum FileProcessState
		{
			Idle, Processing
		}
		
		/// <summary>
		/// 현재 프로세스에서 관리되는 <see cref="FileItem"/>를 담는 딕셔너리
		/// </summary>
		/// <remarks>
		/// <para>키 : 파일의 <b>절대 경로</b> 문자열</para>
		/// <para>값 : <see cref="FileItem"/>객체</para> 
		/// </remarks>
		private readonly Dictionary<string, FileItem> files = new Dictionary<string, FileItem>(StringComparer.OrdinalIgnoreCase);
		//public long TotalFileSize => files.Values.Sum(file => file.FileSize); // 총 파일 크기 합계 ( 현재 미사용 )
		//public int TotalFileCount => files.Count; // 총 파일 개수 ( 현재 미사용)
		public FileProcessState ProcessState { get; private set; } = FileProcessState.Idle; // 현재 파일 처리 상태

		/// <summary>
		/// <see cref="files"/>를 기반으로, 해당 딕셔너리의 스냅샷을 읽기 전용 컬렉션으로 제공하는 프로퍼티
		/// </summary>
		public IReadOnlyList<FileItem> Files => files.Values.ToList(); 

		/// <summary>이미 처리 중이면 중복 실행을 거부</summary>
		internal bool TryStartProcess()
		{
			if (ProcessState == FileProcessState.Processing) return false;
			ProcessState = FileProcessState.Processing;
			return true;
		}

		/// <summary>성공, 실패 후 공통으로 대기 상태로 복원</summary>
		internal void EndProcess() => ProcessState = FileProcessState.Idle;

		/// <summary>현재 작업 목록 초기화. 실행 중인 작업은 완료된 뒤에 초기화</summary>
		internal void ClearFiles()
		{
			if (ProcessState == FileProcessState.Processing)
				throw new InvalidOperationException("파일 처리 중에는 작업 목록을 초기화할 수 없습니다.");
			files.Clear();
		}
		/// <summary>새 처리 요청이 들어오면 해당 파일 목록으로 교체</summary>
		internal void ReplaceFiles(IEnumerable<FileItem> requestedFiles)
		{
			if (ProcessState == FileProcessState.Processing)
				throw new InvalidOperationException("파일 처리 중에는 작업 목록을 교체할 수 없습니다.");
			if (requestedFiles == null) throw new ArgumentNullException(nameof(requestedFiles));
			var replacement = new Dictionary<string, FileItem>(StringComparer.OrdinalIgnoreCase);
			foreach (var item in requestedFiles)
			{
				var snapshot = item.CreateSnapshot();
				replacement[snapshot.FilePath] = snapshot;
			}

			// 새 목록 구성이 성공한 뒤에만 기존 목록을 교체
			files.Clear();
			foreach (var pair in replacement)
				files.Add(pair.Key, pair.Value);
			
		}
	}
}



///// <summary> 해당 메소드와 하단의 메소드 둘 다 해당 뷰에서 처리 하는게 더 깔끔해서 Deprecated 처리
///// 받은 <see cref="FileItem"/>`을 <see cref="FileController"/>에서 제거하는 메서드
///// </summary>
///// <param name="file">제거 할 <see cref="FileItem"/> 객체</param>
//internal void DeleteFile(FileItem file)
//{
//	if (files.ContainsKey(file.FilePath)) // 파일 존재 여부 한번 확인
//	{
//		files.Remove(file.FilePath);
//	}
//}

///// <summary>
///// 받은 <see cref="FileItem"/>`을 <see cref="FileController"/>에서 제거하는 메서드
///// <para><em>파일 경로 기반 오버로딩이긴 한데, 쓸 진 모르겠는데 일단 구현</em></para>
///// </summary>
///// <param name="filepath">제거 할 파일의 경로의 <see cref="string"/></param>
//internal void DeleteFile(string filepath)
//{
//	if (files.ContainsKey(filepath)) // 파일 존재 여부 한번 확인
//	{
//		files.Remove(filepath);
//	}
//}

///// <summary> Deprecated, ReplaceFiles()로 대체됨
///// 현재 프로세스의 FileItem들을 종합적으로 모아, 관리하는 클래스
///// </summary>
///// <param name="newFiles">이번 batch에 추가 되는 파일들</param>
//internal void AppendFile(List<FileItem> newFiles){
//	foreach (var file in newFiles)
//	{
//		files[file.FilePath] = file;
//	}
//}