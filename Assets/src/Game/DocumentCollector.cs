using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Bridges paper objects to the code-digit system. The digit and the text come from config.documents,
    /// so a new document is added in JSON without touching code.
    /// </summary>
    public class DocumentCollector : MonoBehaviour
    {
        public string Digit { get; private set; }
        public string Text { get; private set; }

        private bool collected;

        public void Setup(string digit, string text)
        {
            Digit = digit;
            Text = text;
        }

        /// <summary>Called once by InspectableVaporize right before the paper disappears.</summary>
        public void Collect()
        {
            if (collected) return;
            collected = true;
            var s = GameSession.Instance;
            if (s == null) return;
            s.CollectDocument(name, Digit, Text);
        }
    }
}
