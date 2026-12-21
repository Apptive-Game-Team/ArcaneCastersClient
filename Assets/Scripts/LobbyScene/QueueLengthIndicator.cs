using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace LobbyScene
{
    public class QueueLengthIndicator : MonoBehaviour
    {
        [SerializeField] private TMP_Text _queueLengthText;
        [SerializeField] private LocalizedString _queueLengthLocalizedString;

        private string label;
        private int? length;

        private void OnEnable()
        {
            _queueLengthLocalizedString.StringChanged += UpdateLabel;
            QueueLengthEventStream.Subscribe(UpdateLength);
        }

        private void OnDisable()
        {
            QueueLengthEventStream.Unsubscribe(UpdateLength);
            _queueLengthLocalizedString.StringChanged -= UpdateLabel;
            label = null;
            length = null;
        }

        private void UpdateLabel(string value)
        {
            label = value;
            Render();
        }

        private void UpdateLength(int? value)
        {
            length = value;
            Render();
        }

        private void Render()
        {
            _queueLengthText.text = length.HasValue && label != null ? $"{label} {length.Value}" : string.Empty;
        }
    }
}
