using System;
using System.Collections.Generic;
using Dravio.Domain.Core;
using Dravio.Domain.Progression;

namespace Dravio.Audio
{
    public sealed class SpatialAmbienceSpec
    {
        public readonly string Id, Landmark, NoteVi;
        public SpatialAmbienceSpec(string id, string landmark, string note) { Id = id; Landmark = landmark; NoteVi = note; }
    }

    /// <summary>Spec §2.1: five 3D loops placed on diorama landmarks (ids from Environment/WorldDiorama/Phase1Layout.json).</summary>
    public static class SpatialAmbienceLayout
    {
        public const float SpatialBlend = .85f;
        public const float MinDistance = 6f, MaxDistance = 32f;

        public static readonly SpatialAmbienceSpec[] All =
        {
            // The lotus pond is the Zone 1 waterfall pool; the coral sanctuary carries the 3-step cascade foam VFX.
            new SpatialAmbienceSpec("AMB_LotusWaterfall", "LM_LotusPond", "Nước chảy róc rách trong nhẹ"),
            new SpatialAmbienceSpec("AMB_AquaticCascades", "LM_CoralSanctuary", "Thác nước dày và vang hơn"),
            new SpatialAmbienceSpec("AMB_CrystalHum", "LM_CrystalShrine", "Tiếng ngân pha lê trầm rất dịu"),
            new SpatialAmbienceSpec("AMB_WindmillCreak", "LM_WindmillOutpost", "Gió luồn cánh buồm, gỗ xoay êm"),
            new SpatialAmbienceSpec("AMB_CherryLeaves", "LM_CherryBlossom", "Lá xào xạc nhẹ, chim hót thưa"),
        };

        /// <summary>Unity's logarithmic roll-off shape (1 inside MinDistance, MinDistance/d beyond, 0 past MaxDistance).
        /// Used by tests and the debug overlay; the AudioSource does the real attenuation.</summary>
        public static float Attenuation(float distance)
        {
            if (float.IsNaN(distance) || distance >= MaxDistance) return 0f;
            if (distance <= MinDistance) return 1f;
            return MinDistance / distance;
        }
    }

    public readonly struct AudioCue
    {
        public readonly string SfxId;
        /// <summary>Dragon the sound belongs to (3D position), or null for a 2D UI/world sound.</summary>
        public readonly string DragonUid;
        public AudioCue(string sfx, string uid) { SfxId = sfx; DragonUid = uid; }
        public override string ToString() => SfxId + (DragonUid != null ? "@" + DragonUid : "");
    }

    /// <summary>
    /// Maps accepted Domain events to SFX. Only events the Domain already raises are used; nothing here can change
    /// game state. Sounds without a Domain event (plot tap, harvest, skills, buttons) are played by the UI that owns
    /// the action through <see cref="SanctuaryAudio.Play"/>.
    /// </summary>
    public static class LivingWorldAudioCues
    {
        public static void FromEvents(IReadOnlyList<DomainEvent> events, List<AudioCue> into)
        {
            into.Clear();
            if (events == null) return;
            foreach (var e in events)
            {
                switch (e)
                {
                    case EggTapped _: into.Add(new AudioCue(SanctuarySfxCatalog.EggWiggle, null)); break;
                    case DragonHatched h: into.Add(new AudioCue(SanctuarySfxCatalog.EggHatch, h.DragonUid)); break;
                    case DragonPetted p: into.Add(new AudioCue(SanctuarySfxCatalog.PetPurr, p.DragonUid)); break;
                    case FoodConsumed f: into.Add(new AudioCue(SanctuarySfxCatalog.Eat, f.DragonUid)); break;
                    // Growth stage change is today's Domain "level up"; the 4-step feed level from the progression thread maps here too once it lands.
                    case StageChanged s: into.Add(new AudioCue(SanctuarySfxCatalog.DragonLevelUp, s.DragonUid)); break;
                    case HabitatUnlocked _: into.Add(new AudioCue(SanctuarySfxCatalog.HabitatBuild, null)); break;
                    case SanctuaryProjectBuilt _: into.Add(new AudioCue(SanctuarySfxCatalog.HabitatBuild, null)); break;
                    case UpgradeBought _: into.Add(new AudioCue(SanctuarySfxCatalog.HabitatUpgrade, null)); break;
                    case ZoneUnlocked _: into.Add(new AudioCue(SanctuarySfxCatalog.VeilDissolve, null)); break;
                    case QuestRewarded _: into.Add(new AudioCue(SanctuarySfxCatalog.UiQuestClaim, null)); break;
                    case AchievementUnlocked _: into.Add(new AudioCue(SanctuarySfxCatalog.UiQuestClaim, null)); break;
                }
            }
            // One claim chime per batch even if several quests close at once.
            int claims = 0;
            for (int i = into.Count - 1; i >= 0; i--)
                if (into[i].SfxId == SanctuarySfxCatalog.UiQuestClaim && ++claims > 1) into.RemoveAt(i);
        }
    }
}
