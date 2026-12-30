using System.Collections.Generic;

namespace ImageFit
{
    internal static class Strings
    {
        // English, Vietnamese. Keys also cover per-file errors and live status.
        public static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]> {
            {"language", new[]{"Language", "Ngôn ngữ"}},
            {"subtitle", new[]{"Resize and convert local photos. Your originals stay intact.", "Đổi kích thước và định dạng ảnh trên máy. Ảnh gốc được giữ nguyên."}},
            {"settings", new[]{"Output settings", "Thiết lập ảnh xuất"}},
            {"sizeMode", new[]{"Resize mode", "Chế độ đổi kích thước"}},
            {"original", new[]{"Keep original dimensions", "Giữ kích thước gốc"}},
            {"fit", new[]{"Fit inside · shrink only", "Thu nhỏ vừa khung"}},
            {"crop", new[]{"Fill frame · center crop", "Lấp đầy khung · cắt ở giữa"}},
            {"preset", new[]{"Dimension preset", "Kích thước mẫu"}},
            {"presetCustom", new[]{"Custom dimensions", "Tùy chỉnh kích thước"}},
            {"width", new[]{"Width (px)", "Rộng (px)"}}, {"height", new[]{"Height (px)", "Cao (px)"}},
            {"rotate", new[]{"Clockwise rotation", "Xoay theo chiều kim đồng hồ"}},
            {"format", new[]{"Output format", "Định dạng xuất"}},
            {"quality", new[]{"JPEG quality (1–100)", "Chất lượng JPEG (1–100)"}},
            {"maxKb", new[]{"Max JPEG size in KB (optional, 10–32768)", "Giới hạn dung lượng JPEG tối đa KB (tùy chọn, 10–32768)"}},
            {"dpi", new[]{"Keep source print resolution (DPI)", "Giữ độ phân giải in của ảnh gốc (DPI)"}},
            {"metadata", new[]{"EXIF, GPS and text tags are removed. Default print resolution is 96 DPI. JPEG uses a white background.", "Xóa EXIF, GPS và các thẻ văn bản. Độ phân giải in mặc định là 96 DPI. JPEG dùng nền trắng."}},
            {"folder", new[]{"Output folder", "Thư mục lưu ảnh"}}, {"browse", new[]{"Browse…", "Chọn…"}},
            {"batch", new[]{"Photo batch", "Danh sách ảnh"}}, {"add", new[]{"Add photos…", "Thêm ảnh…"}},
            {"remove", new[]{"Remove selected", "Bỏ ảnh đã chọn"}}, {"clear", new[]{"Clear list", "Xóa danh sách"}},
            {"generate", new[]{"Preview batch", "Xem trước loạt ảnh"}}, {"save", new[]{"Save copies", "Lưu bản sao"}},
            {"cancel", new[]{"Stop after this photo", "Dừng sau ảnh này"}},
            {"thumbnail", new[]{"Selected output preview", "Xem trước ảnh xuất đã chọn"}},
            {"empty", new[]{"Add or drop PNG and JPEG files to begin.", "Thêm hoặc thả tệp PNG và JPEG để bắt đầu."}},
            {"pending", new[]{"Awaiting preview", "Chờ xem trước"}},
            {"changed", new[]{"Preview the batch to see output names, dimensions and file sizes.", "Xem trước để kiểm tra tên, kích thước và dung lượng ảnh xuất."}},
            {"rendering", new[]{"Preparing {0} of {1}…", "Đang chuẩn bị ảnh {0}/{1}…"}},
            {"saving", new[]{"Saving {0} of {1}…", "Đang lưu ảnh {0}/{1}…"}},
            {"ready", new[]{"Ready to save {0} of {1} photos.", "Có thể lưu {0}/{1} ảnh."}},
            {"stopped", new[]{"Stopped. {0} copies are ready to save.", "Đã dừng. Có thể lưu {0} bản sao."}},
            {"complete", new[]{"Saved {0} of {1} requested copies.", "Đã lưu {0}/{1} bản sao đã yêu cầu."}},
            {"saved", new[]{"Saved", "Đã lưu"}}, {"bytes", new[]{"bytes", "byte"}},
            {"badFolder", new[]{"Choose an existing output folder.", "Hãy chọn một thư mục lưu ảnh hiện có."}},
            {"badSize", new[]{"Use whole pixel dimensions from 1 to 16,384 and at most 24 million pixels.", "Nhập số điểm ảnh nguyên từ 1 đến 16.384, tối đa 24 triệu điểm ảnh."}},
            {"badQuality", new[]{"JPEG quality must be a whole number from 1 to 100.", "Chất lượng JPEG phải là số nguyên từ 1 đến 100."}},
            {"badCap", new[]{"Max JPEG size must be blank, 0, or 10–32768 KB.", "Giới hạn KB phải để trống, bằng 0 hoặc từ 10 đến 32768 KB."}},
            {"capExceeded", new[]{"Cannot meet KB ceiling above quality floor (35). Use smaller dimensions or raise KB cap.", "Không đạt được trần KB ở ngưỡng chất lượng tối thiểu (35). Hãy giảm kích thước ảnh hoặc tăng trần KB."}},
            {"limit", new[]{"The batch holds up to 32 distinct files. Remove photos to add more.", "Mỗi loạt chứa tối đa 32 tệp khác nhau. Hãy bỏ bớt ảnh trước khi thêm."}},
            {"large", new[]{"Exceeds 32 MiB, 16,384 px per side or 24 million pixels.", "Vượt 32 MiB, 16.384 điểm ảnh mỗi cạnh hoặc 24 triệu điểm ảnh."}},
            {"budget", new[]{"Preview memory limit reached (96 MiB). Use a smaller batch.", "Đạt giới hạn bộ nhớ xem trước (96 MiB). Hãy giảm số ảnh."}},
            {"animated", new[]{"Animated PNG skipped. Export a single frame first.", "Đã bỏ qua PNG động. Hãy xuất một khung hình trước."}},
            {"gif", new[]{"GIF skipped. Convert a single frame to PNG or JPEG first.", "Đã bỏ qua GIF. Hãy đổi một khung hình sang PNG hoặc JPEG trước."}},
            {"invalid", new[]{"Cannot read this image. Choose a valid PNG or JPEG.", "Không thể đọc ảnh. Hãy chọn tệp PNG hoặc JPEG hợp lệ."}},
            {"readFailed", new[]{"Cannot access this file. Check its location and permissions.", "Không thể truy cập tệp. Hãy kiểm tra vị trí và quyền đọc."}},
            {"nameTooLong", new[]{"Choose a shorter output folder or source name.", "Hãy chọn đường dẫn ngắn hơn hoặc đổi tên ảnh gốc."}},
            {"writeFailed", new[]{"Could not save. Check space, access and name conflicts, then preview again.", "Không thể lưu. Hãy kiểm tra dung lượng, quyền ghi và tên bị trùng rồi xem trước lại."}}
        };
    }
}
