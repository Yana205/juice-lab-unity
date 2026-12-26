using UnityEngine;

namespace JuiceLab
{
    /// <summary>A saved set of feel values with a name, such as Flat or Over the top. The asset's name is the preset's name.</summary>
    [CreateAssetMenu(menuName = "Juice Lab/Feel Preset", fileName = "NewPreset")]
    public class FeelPreset : ScriptableObject
    {
        [Tooltip("One line on what this preset is for.")]
        [TextArea(1, 3)] public string note;
        public FeelValues values = new FeelValues();
    }
}
