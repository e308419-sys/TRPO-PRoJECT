using LucasoftArts.InfiniteCharacterForge;
using UnityEngine;

/// <summary>
/// Создаёт процедурного пиксельного персонажа (Infinite Character Forge) в момент запуска:
/// PixelCharacterView рисует спрайт по seed/расе, PixelCharacterAnimator проигрывает анимации.
/// В сцене хранятся только параметры генерации, поэтому сцена остаётся лёгкой.
/// </summary>
[DisallowMultipleComponent]
public class CharacterVisual : MonoBehaviour
{
    public CharacterRace race = CharacterRace.Human;
    public int seed = 1;
    public float pixelsPerUnit = 18f;
    public bool stick = false;
    public ForgeAnimation startingAnimation = ForgeAnimation.Idle;

    public PixelCharacterView View { get; private set; }
    public PixelCharacterAnimator Animator { get; private set; }

    private void Awake()
    {
        EnsureBuilt();
    }

    public void EnsureBuilt()
    {
        if (Animator != null) return;

        var spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

        var options = new CoreOptions();
        options.stick = stick;

        var view = gameObject.AddComponent<PixelCharacterView>();
        view.race = race;
        view.seed = seed;
        view.options = options;
        view.pixelsPerUnit = pixelsPerUnit;
        view.generateOnAwake = false;
        view.GenerateFromSeed(seed);
        View = view;

        var animator = gameObject.AddComponent<PixelCharacterAnimator>();
        animator.startingAnimation = startingAnimation;
        animator.restAnimation = ForgeAnimation.Idle;
        Animator = animator;
    }
}
