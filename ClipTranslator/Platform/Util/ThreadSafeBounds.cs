using System.Windows;

namespace ClipTranslator.Platform.Util
{
    public class ThreadSafeBounds
    {
        public Rect Value
        {
            get
            {
                lock (_lock)
                {
                    return _bounds;
                }
            }
            set
            {
                lock (_lock)
                {
                    _bounds = value;
                }
            }
        }

        private object _lock = new object();
        private Rect _bounds;
    }
}
