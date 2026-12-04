using UnityEngine;

[CreateAssetMenu(menuName = "Tenebrosus/Book Investigation Page", fileName = "InvestigationPage")]
public class InvestigationPage : BookPage
{
    [SerializeField] private string title;
    [SerializeField] [TextArea] private string subtitle;

    public override string Title => title;
    public override string Subtitle => subtitle;
}
