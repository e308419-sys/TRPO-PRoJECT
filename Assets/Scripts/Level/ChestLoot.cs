using Cainos.PixelArtPlatformer_VillageProps;
using UnityEngine;

/// <summary>
/// Сундук, который открывается при касании героем и выдаёт награду:
/// случайное количество желудей или лечение (а при полном здоровье — жёлуди).
/// </summary>
[DisallowMultipleComponent]
public class ChestLoot : MonoBehaviour
{
    public Chest chest;
    public LevelAudio audioPlayer;

    private bool _opened;

    private void Awake()
    {
        if (chest == null) chest = GetComponentInChildren<Chest>(true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_opened) return;

        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;
        if (player.level != null && !player.level.IsPlaying) return;

        _opened = true;

        var trigger = GetComponent<Collider2D>();
        if (trigger != null) trigger.enabled = false;

        if (chest != null) chest.Open();
        if (audioPlayer != null) audioPlayer.PlayChest();

        bool wantsHeal = Random.value < 0.45f;

        if (wantsHeal && !player.IsAtFullHealth)
        {
            player.Heal(1);
            player.ShowNotice("Сундук: +1 здоровье");
        }
        else
        {
            int acorns = Random.Range(3, 7);
            player.AddAcorns(acorns);
            player.ShowNotice("Сундук: +" + acorns + " желудей");
        }
    }
}
