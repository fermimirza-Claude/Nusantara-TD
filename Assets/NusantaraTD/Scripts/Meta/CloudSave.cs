using System;
#if NTD_GPGS && UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace NusantaraTD
{
    /// <summary>Penyedia simpanan cloud. Callback boleh datang dari thread mana pun (CloudSync memindahkannya ke main thread).</summary>
    public interface ICloudSave
    {
        /// <summary>Plugin/servis tersedia di build ini.</summary>
        bool Available { get; }
        bool SignedIn { get; }
        /// <summary>interactive=false: masuk diam-diam (otomatis saat start). true: tampilkan dialog akun Google Play.</summary>
        void SignIn(bool interactive, Action<bool> done);
        /// <summary>ok=false bila gagal (offline, error). ok=true dengan data kosong = belum ada simpanan di cloud.</summary>
        void Load(Action<bool, byte[]> done);
        void Save(byte[] data, TimeSpan playedTime, string description, Action<bool> done);
    }

    /// <summary>Dipakai di Editor, platform lain, atau build tanpa plugin Google Play Games: game tetap jalan dengan simpanan lokal.</summary>
    public sealed class NullCloudSave : ICloudSave
    {
        public bool Available => false;
        public bool SignedIn => false;
        public void SignIn(bool interactive, Action<bool> done) => done(false);
        public void Load(Action<bool, byte[]> done) => done(false, null);
        public void Save(byte[] data, TimeSpan playedTime, string description, Action<bool> done) => done(false);
    }

#if NTD_GPGS && UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>
    /// Google Play Games Services v2 — Saved Games (satu slot). Aktif otomatis bila plugin
    /// "Google Play Games plugin for Unity" terimpor (menu Siapkan Proyek menambahkan define NTD_GPGS).
    /// </summary>
    public sealed class GpgsCloudSave : ICloudSave
    {
        const string Slot = "nusantaratd_progres";
        bool signedIn;

        public GpgsCloudSave() { PlayGamesPlatform.Activate(); }

        public bool Available => true;
        public bool SignedIn => signedIn;

        public void SignIn(bool interactive, Action<bool> done)
        {
            Action<SignInStatus> cb = status => { signedIn = status == SignInStatus.Success; done(signedIn); };
            if (interactive) PlayGamesPlatform.Instance.ManuallyAuthenticate(cb);
            else PlayGamesPlatform.Instance.Authenticate(cb);
        }

        void Open(Action<ISavedGameMetadata> done)
        {
            PlayGamesPlatform.Instance.SavedGame.OpenWithAutomaticConflictResolution(
                Slot, DataSource.ReadCacheOrNetwork, ConflictResolutionStrategy.UseLongestPlaytime,
                (status, meta) => done(status == SavedGameRequestStatus.Success ? meta : null));
        }

        public void Load(Action<bool, byte[]> done)
        {
            if (!signedIn) { done(false, null); return; }
            Open(meta =>
            {
                if (meta == null) { done(false, null); return; }
                PlayGamesPlatform.Instance.SavedGame.ReadBinaryData(meta,
                    (status, data) => done(status == SavedGameRequestStatus.Success, data));
            });
        }

        public void Save(byte[] data, TimeSpan playedTime, string description, Action<bool> done)
        {
            if (!signedIn) { done(false); return; }
            Open(meta =>
            {
                if (meta == null) { done(false); return; }
                var update = new SavedGameMetadataUpdate.Builder()
                    .WithUpdatedPlayedTime(playedTime)
                    .WithUpdatedDescription(description)
                    .Build();
                PlayGamesPlatform.Instance.SavedGame.CommitUpdate(meta, update, data,
                    (status, _) => done(status == SavedGameRequestStatus.Success));
            });
        }
    }
#endif
}
