using Dravio.Platform;

namespace Dravio
{
    /// <summary>What the title screen shows for the session state (Docs/DRAVIO_SAVE_PERFORMANCE_AND_RELEASE_SPEC.md 4).</summary>
    public enum TitleMode { Loading, Menu, Recover, NeedsUpdate, ReadOnly, Conflict }

    /// <summary>
    /// Title screen and settings text and rules. Plain C# (tested): the MonoBehaviour <see cref="DravioTitleScreen"/> only
    /// draws what this returns. A save that cannot be read never leaves the player on a blank screen.
    /// </summary>
    public static class TitleScreenPolicy
    {
        public static TitleMode ModeOf(SessionStatus status) => status switch
        {
            SessionStatus.Loading => TitleMode.Loading,
            SessionStatus.Ready => TitleMode.Menu,
            SessionStatus.Unrecoverable => TitleMode.Recover,
            SessionStatus.NewerVersion => TitleMode.NeedsUpdate,
            SessionStatus.ReadOnly => TitleMode.ReadOnly,
            _ => TitleMode.Conflict,
        };

        /// <summary>"new" = no save was found: the first button starts the game, otherwise it continues it.</summary>
        public static bool HasProgress(string loadedFrom) => !string.IsNullOrEmpty(loadedFrom) && loadedFrom != "new";

        public static string PlayLabel(string loadedFrom, bool vi) => HasProgress(loadedFrom) ? (vi ? "Tiếp tục" : "Continue") : (vi ? "Bắt đầu" : "Start");

        /// <summary>"New game" only makes sense when there is progress to replace.</summary>
        public static bool ShowNewGame(TitleMode mode, string loadedFrom) => mode == TitleMode.Menu && HasProgress(loadedFrom);

        /// <summary>Quit button: desktop builds only (mobile apps are closed by the system).</summary>
        public static bool ShowQuit(bool mobile, bool web) => !mobile && !web;

        public static string Message(TitleMode mode, bool vi) => mode switch
        {
            TitleMode.Loading => vi ? "Đang mở khu bảo tồn…" : "Opening the sanctuary…",
            TitleMode.Recover => vi
                ? "Không đọc được dữ liệu lưu (cả 2 bản sao lưu). Bạn có thể bắt đầu lại; dữ liệu hỏng vẫn được giữ lại trong máy."
                : "The save (and both backups) could not be read. You can start over; the damaged data is kept on this device.",
            TitleMode.NeedsUpdate => vi
                ? "Dữ liệu lưu được tạo bởi phiên bản Dravio mới hơn. Hãy cập nhật game để chơi tiếp, dữ liệu không bị thay đổi."
                : "This save was made by a newer Dravio. Update the game to keep playing; the save is left untouched.",
            TitleMode.ReadOnly => vi
                ? "Dravio đang mở ở một cửa sổ khác. Ở đây chỉ xem được, tiến trình không được lưu."
                : "Dravio is open in another window. Here you can only look around; nothing is saved.",
            TitleMode.Conflict => vi
                ? "Một cửa sổ khác vừa lưu tiến trình mới hơn. Tải lại để chơi tiếp từ bản đó."
                : "Another window just saved newer progress. Reload to continue from it.",
            _ => "",
        };

        public static string NewGameConfirm(bool vi) => vi
            ? "Bắt đầu một khu bảo tồn mới? Tiến trình hiện tại được cất vào bản sao lưu (backup1) chứ không bị xóa ngay."
            : "Start a new sanctuary? Your current progress is moved to the backup (backup1), not deleted right away.";

        /// <summary>Slider label: "Nhạc 70%".</summary>
        public static string VolumeLabel(string name, float linear) => name + " " + (int)System.Math.Round(System.Math.Max(0, System.Math.Min(1, linear)) * 100) + "%";
    }
}
