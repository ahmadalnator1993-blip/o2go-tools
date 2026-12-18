namespace MomNext
{
    /// Seams between the parts of the game that are built side by side. Each is a partial method: the part that owns it
    /// implements it in its own file (HaraGame.Progress.cs, HaraGame.Album.cs); with no implementation the call is removed.
    public sealed partial class HaraGame
    {
        /// After any run, once its coins are banked and before the result screen: stage is true for a campaign stage.
        partial void ProgressAfterRun(bool stage, bool won);
        /// After any run, the album's turn: stickers, failure trophies, the word hunt, the hara.
        partial void AlbumAfterRun(bool stage);
        /// The kid picked up a letter of the word hunt in the run (EndlessDirector fires "letter").
        partial void OnLetter();
    }
}
