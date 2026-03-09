//using Microsoft.Maui.Storage;
//using static MauiApp1.Components.Pages.TaskBoard;

//public interface IImageAttachmentService
//{
//    Task<List<TaskImageAttachment>> PickAndSaveImagesAsync();
//}

//public sealed class ImageAttachmentService : IImageAttachmentService
//{
//    public async Task<List<TaskImageAttachment>> PickAndSaveImagesAsync()
//    {
//        // Must be on UI thread for WinUI picker stability
//        return await MainThread.InvokeOnMainThreadAsync(async () =>
//        {
//            var results = new List<TaskImageAttachment>();

//            var files = await FilePicker.PickMultipleAsync(new PickOptions
//            {
//                PickerTitle = "Select images",
//                FileTypes = FilePickerFileType.Images
//            });

//            if (files == null) return results;

//            var baseDir = Path.Combine(FileSystem.AppDataDirectory, "task-images");
//            Directory.CreateDirectory(baseDir);

//            foreach (var f in files)
//            {
//                // Copy into app storage
//                var ext = Path.GetExtension(f.FileName);
//                var savedName = $"{Guid.NewGuid():N}{ext}";
//                var savedPath = Path.Combine(baseDir, savedName);

//                await using (var inStream = await f.OpenReadAsync())
//                await using (var outStream = File.Create(savedPath))
//                {
//                    await inStream.CopyToAsync(outStream);
//                }

//                // Build preview data URL (safe for WebView2)
//                // NOTE: If your images are huge, we can add resizing later.
//                var bytes = await File.ReadAllBytesAsync(savedPath);
//                var b64 = Convert.ToBase64String(bytes);
//                var mime = GetMime(ext);
//                var dataUrl = $"data:{mime};base64,{b64}";

//                results.Add(new TaskImageAttachment
//                {
//                    FilePath = savedPath,
//                    FileName = f.FileName,
//                    PreviewDataUrl = dataUrl
//                });
//            }

//            return results;
//        });
//    }

//    private static string GetMime(string ext) => ext.ToLowerInvariant() switch
//    {
//        ".jpg" or ".jpeg" => "image/jpeg",
//        ".png" => "image/png",
//        ".gif" => "image/gif",
//        ".webp" => "image/webp",
//        _ => "application/octet-stream"
//    };
//}
