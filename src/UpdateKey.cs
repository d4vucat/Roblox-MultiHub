namespace RobloxMultiHub
{
    // The public half of the update signing key. While it is empty, updates are checked by hash only.
    // tools\make-update-key.bat writes it; the private half stays on your PC and never goes into the repository.
    public static class UpdateKey
    {
        public const string PublicKey = "";
    }
}
