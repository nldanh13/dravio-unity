using System;
namespace Dravio.Online
{
    public sealed class CareReceipt
    {
        public string DragonId { get; }
        public bool Pet { get; }
        internal CareReceipt(string dragonId,bool pet){DragonId=dragonId;Pet=pet;}
    }
    public static class OnlineHudPolicy
    {
        // UI estimates only; the server still validates every action and timer.
        public static long RemainingSeconds(long waitMs,long ageMs)
        {
            long remaining=Math.Max(0,Math.Max(0,waitMs)-Math.Max(0,ageMs));
            return remaining/1000+(remaining%1000==0?0:1);
        }
        public static bool TimerReady(long waitMs,long ageMs)=>RemainingSeconds(waitMs,ageMs)==0;
        public static CareReceipt CareFromResult(string id,bool pet,string status)
            =>status=="cared"&&Guid.TryParseExact(id,"D",out _)?new CareReceipt(id,pet):null;
        public static string Feedback(string result)
        {
            switch(result)
            {
                case "online_collect: collected":return "Đã nhận vàng.";
                case "dragon_care: cared":return "Rồng đã được chăm sóc.";
                case "dragon_rename: renamed":return "Đã đổi tên rồng.";
                case "dragon_place: placed":return "Đã cập nhật vị trí rồng.";
                case "origin_action: ok":return "Đã cập nhật sinh cảnh.";
                case "starter_egg_buy: bought":return "Đã đưa trứng vào tổ ấp.";
                case "starter_egg_claim: hatched":
                case "breed_claim: hatched":return "Rồng con đã nở.";
                case "breed_start: started":return "Đã bắt đầu lai tạo.";
                default:
                    if(string.IsNullOrEmpty(result)||result.StartsWith("Đang gửi ",StringComparison.Ordinal))return "";
                    if(result.EndsWith(": cooldown",StringComparison.Ordinal)||result.EndsWith(": early",StringComparison.Ordinal))return "Chưa đến thời điểm thực hiện.";
                    if(result.EndsWith(": insufficient",StringComparison.Ordinal))return "Không đủ vàng.";
                    if(result.EndsWith(": conflict",StringComparison.Ordinal))return "Dữ liệu đã thay đổi. Kiểm tra lại trước khi thực hiện.";
                    if(result.EndsWith(": full",StringComparison.Ordinal)||result.EndsWith(": budget",StringComparison.Ordinal))return "Đã đạt giới hạn sức chứa hoặc sản xuất.";
                    if(result.EndsWith(": related",StringComparison.Ordinal))return "Không thể lai hai rồng có quan hệ huyết thống.";
                    if(result.EndsWith(": empty",StringComparison.Ordinal))return "Chưa có vàng để nhận.";
                    if(result.EndsWith(": locked",StringComparison.Ordinal)||result.EndsWith(": requirements",StringComparison.Ordinal))return "Chưa đủ điều kiện mở khóa.";
                    if(result.EndsWith(": unsuitable",StringComparison.Ordinal))return "Sinh cảnh không phù hợp.";
                    return "Máy chủ chưa chấp nhận thao tác. Kiểm tra tiến trình.";
            }
        }
    }
}
