using System;

namespace TruckShelfScreen
{
    public static class Api
    {
        //写入某页文字
        public static void SetPageText(int page, string text, bool sync = false)
            => ScreenUI.SetPageText(page, text, sync);

        //给某页挂取值委托
        public static void SetPageProvider(int page, Func<string> provider, bool sync = false)
            => ScreenUI.SetPageProvider(page, provider, sync);

        //获取某页文字
        public static string GetPageText(int page)
            => ScreenUI.GetPageText(page);

        //清空某页文字
        public static void ClearPage(int page, bool sync = false)
            => ScreenUI.ClearPage(page, sync);

        //主机交还
        public static void ReleasePage(int page)
            => ScreenUI.ReleasePage(page);

        //切页
        public static bool ShowPage(int page, bool sync = false)
            => ScreenUI.ShowPage(page, sync);
    }
}