using System;
using System.IO;

namespace BiteBack.Prototype
{
    public sealed class BiteBackProfileRepository
    {
        readonly string path;
        readonly Func<LocalProfile, string> serialize;
        readonly Func<string, LocalProfile> deserialize;
        readonly Action<string, string> write;
        public LocalProfile Profile { get; private set; }

        public BiteBackProfileRepository(string path, LocalProfile legacy,
            Func<LocalProfile, string> serialize, Func<string, LocalProfile> deserialize,
            Action<string, string> write = null)
        {
            this.path = path; this.serialize = serialize; this.deserialize = deserialize;
            this.write = write ?? BiteBackAtomicSave.Write;
            Profile = File.Exists(path) ? deserialize(File.ReadAllText(path)) : legacy;
            if (Profile == null) throw new InvalidDataException("Invalid Bite Back profile");
            Profile.Sanitize();
            Save();
        }
        public void Save() { write(path, serialize(Profile)); }
        public bool Grant(string id, string transaction, int quantity)
        {
            var next = deserialize(serialize(Profile));
            var result = BiteBackShopRules.Grant(next, id, transaction, quantity);
            if (result != BiteBackGrantResult.Granted && result != BiteBackGrantResult.AlreadyGranted) return false;
            if (id == BiteBackShopCatalog.NoAds) next.noForcedAds = true;
            Commit(next);
            return true;
        }
        public void ResetProgress()
        { Commit(BiteBackProgressRules.Reset(Profile)); }

        public int RecoverPurchasedCash()
        {
            var next = deserialize(serialize(Profile));
            int recovered = BiteBackProgressRules.Recover(next);
            if (recovered > 0) Commit(next);
            return recovered;
        }

        public void SetNoForcedAds(bool owned)
        {
            if (Profile.noForcedAds == owned) return;
            var next = deserialize(serialize(Profile));
            next.noForcedAds = owned;
            Commit(next);
        }
        void Commit(LocalProfile next)
        {
            write(path, serialize(next));
            Profile = next;
        }
    }
}
