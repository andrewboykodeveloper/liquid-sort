using LiquidSort.Core;

namespace LiquidSort.Unity
{
    internal sealed class PathShopActions : IShopActions
    {
        private readonly PathPresenter _path;

        public PathShopActions(PathPresenter path)
        {
            _path = path;
        }

        public void StoryNext()
        {
            _path.Next();
        }

        public void StorySkip()
        {
            _path.Skip();
        }

        public void Accept()
        {
            _path._orders.OrderCardMain();
        }

        public void NextOrder()
        {
            _path._orders.ResultNext();
        }

        public void Replay()
        {
            _path._orders.ResultAgain();
        }

        public void Home()
        {
            _path.Home();
        }
    }
}
