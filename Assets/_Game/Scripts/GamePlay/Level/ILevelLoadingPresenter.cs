namespace HeroTower.Level
{
    public interface ILevelLoadingPresenter
    {
        void ShowLoading(int levelId);
        void HideLoading();
        void ShowGameplayScreen();
    }
}
