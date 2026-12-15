using System.Collections.Generic;

namespace MaviKirmizi
{
    public enum LiveEventKind { Chat, Like, Gift }

    public struct LiveEvent
    {
        public LiveEventKind Kind;
        public string UserId;
        public string Nickname;
        public string Comment;
        public int LikeCount;
        public string GiftName;
        public int GiftType;
        public int Coins;
        public int RepeatCount;
        public bool RepeatEnd;

        /// <summary>TikTok reports a streak gift many times; only the last report carries the final count.</summary>
        public bool IsUnfinishedStreak => Kind == LiveEventKind.Gift && GiftType == 1 && !RepeatEnd;

        public static LiveEvent Chat(string user, string nickname, string comment) =>
            new LiveEvent { Kind = LiveEventKind.Chat, UserId = user, Nickname = nickname, Comment = comment };

        public static LiveEvent Like(string user, string nickname, int count) =>
            new LiveEvent { Kind = LiveEventKind.Like, UserId = user, Nickname = nickname, LikeCount = count };

        public static LiveEvent Gift(string user, string nickname, string giftName, int coins, int count,
            bool streak = false, bool streakEnd = true) =>
            new LiveEvent
            {
                Kind = LiveEventKind.Gift, UserId = user, Nickname = nickname, GiftName = giftName, Coins = coins,
                RepeatCount = count, GiftType = streak ? 1 : 0, RepeatEnd = streakEnd
            };
    }

    /// <summary>Where viewer actions come from. Implementations may receive on any thread but must hand events over in Poll.</summary>
    public interface ILiveEventSource
    {
        string Status { get; }

        /// <summary>Called on the main thread; appends every event that arrived since the last call.</summary>
        void Poll(float deltaSeconds, List<LiveEvent> into);
    }
}
