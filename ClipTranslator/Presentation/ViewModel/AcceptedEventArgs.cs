namespace ClipTranslator.Presentation.ViewModel
{
    public class AcceptedEventArgs : EventArgs
    {
        public bool Accepted { get; init; }

        public AcceptedEventArgs(bool accepted)
        {
            Accepted = accepted;
        }
    }
}
