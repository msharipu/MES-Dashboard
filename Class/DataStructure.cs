using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;

namespace MauiApp1
{
    #region Uses in ToolUtilization
    public class MesTool
    {
        public string ResId { get; set; }
        public string ResDesc { get; set; }
        public string ResType { get; set; }
        public string ResGrp1 { get; set; }
        public string ResGrp2 { get; set; }
        public string ResGrp3 { get; set; }
        public string ResGrp4 { get; set; }
        public string ResGrp5 { get; set; }
        public string ResCmf1 { get; set; }
        public string ResCmf2 { get; set; }
        public string ResCmf3 { get; set; }
        public string ResCmf4 { get; set; }
        public string ResCmf5 { get; set; }
        public string ResCmf6 { get; set; }
        public string ResCmf7 { get; set; }
        public string ResCmf8 { get; set; }
        public string ResCmf9 { get; set; }
        public string ResCmf10 { get; set; }
        public string ResCmf11 { get; set; }
        public string ResCmf12 { get; set; }
        public string ResCmf13 { get; set; }
        public string ResCmf14 { get; set; }
        public string ResCmf15 { get; set; }
        public string ResCmf16 { get; set; }
        public string ResCmf17 { get; set; }
        public string ResCmf18 { get; set; }
        public string ResCmf19 { get; set; }
        public string ResCmf20 { get; set; }
        public string AreaId { get; set; }
        public string SubAreaId { get; set; }
        public string PmSchEnableFlag { get; set; }

        public string CreateUserId { get; set; }
        public string CreateTime { get; set; }
        public string UpdateUserId { get; set; }
        public string UpdateTime { get; set; }
        public string ResUpDownFlag { get; set; }
        public string ResPriSts { get; set; }
        public string ResSts1 { get; set; }
        public string ResSts2 { get; set; }
        public string ResSts3 { get; set; }
        public string ResSts4 { get; set; }
        public string ResSts5 { get; set; }
        public string ResSts6 { get; set; }
        public string ResSts7 { get; set; }
        public string ResSts8 { get; set; }
        public string ResSts9 { get; set; }
        public string ResSts10 { get; set; }
        public string ResCtrlMode { get; set; }
        public string ResProcMode { get; set; }
        public string LastRecipeId { get; set; }
        public int ProcCount { get; set; }
        public string LastStartTime { get; set; }
        public string LastEndTime { get; set; }
        public string LastDownTime { get; set; }
        public string LastEventId { get; set; }
        public string LastEventTime { get; set; }
        public string ResShortDesc { get; set; }

        //public List<ToolPort> PortInfo = new List<ToolPort>() ;
        public List<PortDetail> Ports = new List<PortDetail>();

        //  public static int WordCount(this string str) =>
        //str.Split([' ', '.', '?'], StringSplitOptions.RemoveEmptyEntries).Length;
        //public static string FormatDate(this string s)
        //{
        //    if (string.IsNullOrWhiteSpace(s) || s.Length < 8) return "";
        //    try { return DateTime.ParseExact(s[..14], "yyyyMMddHHmmss", null).ToString("yyyy-MM-dd HH:mm"); }
        //    catch { return s; }
        //}


    }

    public class PortDetail
    {
        public string AscObjId { get; set; }
        public string RsvObjId { get; set; }

        public string PortCmf1 { get; set; }
        public string PortCmf2 { get; set; }
        public string PortCmf5 { get; set; }
        public string PortCmf6 { get; set; }
        public string PortCmf7 { get; set; }
        public string PortCmf8 { get; set; }
        public string PortCmf9 { get; set; }
        public string PortCmf10 { get; set; }

        public string LotId { get; set; }
        public string PortDesc { get; set; }
        public string ResId { get; set; }
        public string SubresId { get; set; }
        public string CrrId { get; set; }
        public string CreateUserId { get; set; }
        public string UpdateUserId { get; set; }
        public string CreateTime { get; set; } // could be DateTime if stored as date
        public string UpdateTime { get; set; } // could be DateTime if stored as date
        public string PortId { get; set; }
        public string TrsState { get; set; }

        public int? PortSeq { get; set; }
        public long? LastHistSeq { get; set; }

        public string AscState { get; set; }
        public string AccState { get; set; }
        public string RsvState { get; set; }
        public string BcrStatusFlag { get; set; }
        public string PortType { get; set; }
    }
    #endregion

    #region Uses in WIP
    public class LotInfo
    {
        public string LotId { get; set; }
        public string Status { get; set; }
        public string Step { get; set; }
    }

    public class ToolStatus
    {
        public string ToolId { get; set; }
        public string Status { get; set; } // "Running", "Idle", "Down"
        public DateTime LastUpdate { get; set; }
    }
    #endregion

    #region Uses in Ceis Page
    public class CeisMsgLog
    {
        public string ResId { get; set; } = string.Empty;
        public DateTime TranTime { get; set; }
        public int SeqNum { get; set; }
        public string SystemNode { get; set; } = string.Empty;
        public string ServerName { get; set; } = string.Empty;
        public int? SubNo { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string Factory { get; set; } = string.Empty;
        public string? LotId { get; set; }
        public string? MsgId { get; set; }
        public string? MsgType { get; set; }
        public string? MsgText { get; set; }

        public string? MsgCmf1 { get; set; }
        public string? MsgCmf2 { get; set; }
        public string? MsgCmf3 { get; set; }
        public string? MsgCmf4 { get; set; }
        public string? MsgCmf5 { get; set; }
        public string? MsgCmf6 { get; set; }
        public string? MsgCmf7 { get; set; }
        public string? MsgCmf8 { get; set; }
        public string? MsgCmf9 { get; set; }
        public string? MsgCmf10 { get; set; }

        public string? CreateUserId { get; set; }
        public DateTime? CreateTime { get; set; }
        public string? UpdateUserId { get; set; }
        public DateTime? UpdateTime { get; set; }
    }
    #endregion

    #region TASKBOARD
    [Table("TaskAttachments")]
    public sealed class TaskAttachment
    {
        [PrimaryKey]
        public Guid AttachmentId { get; set; }

        [Indexed]
        public Guid TaskId { get; set; }

        public string FileName { get; set; } = "";
        public string StoragePath { get; set; } = "";
        public string ContentType { get; set; } = "";
        public string MimeType
        {
            get => ContentType;
            set => ContentType = value;
        }

        public long SizeBytes { get; set; }
        public string ContentHashSha256 { get; set; } = "";

        public DateTime CreatedAt { get; set; }
        public DateTime? LastSyncedAt { get; set; }
        public DateTime? ServerUpdatedAt { get; set; }

        [Ignore]
        public Guid Id
        {
            get => AttachmentId;
            set => AttachmentId = value;
        }

        [Ignore]
        public string FilePath
        {
            get => StoragePath;
            set => StoragePath = value;
        }

        public string? PreviewDataUrl { get; set; } = ""; // base64 preview for WebView
    }


    public interface IAttachmentPickerService
    {
        Task<List<TaskAttachment>> PickAndSaveAttachmentsAsync();
    }

    public sealed class AttachmentPickerService : IAttachmentPickerService
    {
        public async Task<List<TaskAttachment>> PickAndSaveAttachmentsAsync()
        {
            return await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var list = new List<TaskAttachment>();

                var files = await FilePicker.PickMultipleAsync(new PickOptions
                {
                    PickerTitle = "Select attachments"
                    // No file type restriction => any file
                });

                if (files == null) return list;

                var dir = Path.Combine(FileSystem.AppDataDirectory, "task-attachments");
                Directory.CreateDirectory(dir);

                foreach (var f in files)
                {
                    var ext = Path.GetExtension(f.FileName);
                    var savedName = $"{Guid.NewGuid():N}{ext}";
                    var savedPath = Path.Combine(dir, savedName);

                    await using (var inStream = await f.OpenReadAsync())
                    await using (var outStream = File.Create(savedPath))
                    {
                        await inStream.CopyToAsync(outStream);
                    }

                    list.Add(new TaskAttachment
                    {
                        AttachmentId = Guid.NewGuid(),
                        FileName = f.FileName,
                        StoragePath = savedPath,
                        ContentType = GuessContentType(f.FileName),
                        SizeBytes = new FileInfo(savedPath).Length,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                return list;
            });
        }

        public static string GuessContentType(string fileName)
        {
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".pdf" => "application/pdf",
                ".zip" => "application/zip",
                ".txt" or ".log" => "text/plain",
                _ => "application/octet-stream"
            };
        }

       
    }
    #endregion
}
