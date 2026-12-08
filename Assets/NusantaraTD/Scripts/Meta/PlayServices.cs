namespace NusantaraTD
{
    /// <summary>
    /// Papan peringkat & pencapaian Google Play Games. Hanya aktif bila plugin GPGS terpasang (define NTD_GPGS)
    /// dan ID dari Play Console sudah diisi di bawah; tanpa itu semua pemanggilan diam-diam diabaikan dan
    /// game memakai rekor & pencapaian lokal (Live).
    /// </summary>
    public static class PlayServices
    {
        // Isi dengan ID dari Play Console > Play Games Services > Papan peringkat / Pencapaian.
        public const string BoardWeekly = "";
        public const string BoardEndless = "";

        /// <summary>Peta id pencapaian lokal -> ID Play Console (kosong = belum didaftarkan).</summary>
        static readonly System.Collections.Generic.Dictionary<string, string> AchIds = new System.Collections.Generic.Dictionary<string, string>();

        public static void ReportScore(string board, long score)
        {
            if (string.IsNullOrEmpty(board)) return;
#if NTD_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            GooglePlayGames.PlayGamesPlatform.Instance.ReportScore(score, board, ok => { });
#endif
        }

        public static void Unlock(string localId)
        {
            if (!AchIds.TryGetValue(localId, out var id) || string.IsNullOrEmpty(id)) return;
#if NTD_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            GooglePlayGames.PlayGamesPlatform.Instance.ReportProgress(id, 100.0, ok => { });
#endif
        }

        public static void ShowBoard(string board)
        {
            if (string.IsNullOrEmpty(board)) return;
#if NTD_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            GooglePlayGames.PlayGamesPlatform.Instance.ShowLeaderboardUI(board);
#endif
        }

        public static bool BoardsReady => !string.IsNullOrEmpty(BoardWeekly);
    }
}
