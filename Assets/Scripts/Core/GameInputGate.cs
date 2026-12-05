public static class GameInputGate
{
    // True when a fullscreen menu/transition blocks world interaction
    public static bool IsMenuBlockingWorld =>
        DeductionBoardUI.IsOpen ||
        AntiqueWardrobe.IsMenuOpen ||
        EraManager.IsTransitioning ||
        KeypadLock.IsKeypadOpen ||
        EndgameMemoirUI.IsOpen;

    // True when walking, looking, and camera aiming should pause
    public static bool IsGameplayBlocked =>
        IsMenuBlockingWorld || PlayerInteractor.IsReadingDocument;
}