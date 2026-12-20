using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed partial class CursePresentationTests
{
    static IEnumerable<string> CombatIds => PreCurseCombatAuthoring.Read().Select(a => a.pairID);
    static PreCurseCombatAuthoring.Art CombatArt(string id) => PreCurseCombatAuthoring.Read().Single(a => a.pairID == id);

    [TestCaseSource(nameof(CombatIds))]
    public void CombatFrameImportsRetainExactArtPivotAndFootprint(string id)
    {
        var art = CombatArt(id);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(art.rendererBindings.Single().asset);
        var binding = root.GetComponentInChildren<CurseCombatSpritePresentation>(true);
        var pairs = Get<CursePresentationPalette.Pair[]>(binding, "frames");
        var frames = PreCurseCombatAuthoring.UniqueFrames(art);
        Assert.That(pairs.Length, Is.EqualTo(frames.Length));
        for (int i = 0; i < frames.Length; i++)
        {
            var frame = frames[i]; var pair = pairs[i];
            Assert.That(pair.pixel, Is.EqualTo(PreCurseCombatAuthoring.Original(frame)));
            string path = PreCurseCombatAuthoring.Destination(frame);
            CollectionAssert.AreEqual(File.ReadAllBytes(frame.export), File.ReadAllBytes(path));
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(art.ppu));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(pair.smooth.rect.size / pair.smooth.pixelsPerUnit, Is.EqualTo(pair.pixel.rect.size / pair.pixel.pixelsPerUnit));
            Assert.That(Vector2.Distance(pair.smooth.pivot / pair.smooth.pixelsPerUnit, pair.pixel.pivot / pair.pixel.pixelsPerUnit), Is.LessThan(.00001f));
        }
    }

    [TestCaseSource(nameof(CombatIds))]
    public void CombatFramesFollowExistingSamplerWithoutRestartingOrChangingPresentation(string id)
    {
        using (var state = new State())
        {
            var art = CombatArt(id);
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(art.rendererBindings.Single().asset));
            var binding = root.GetComponentInChildren<CurseCombatSpritePresentation>(true);
            var visual = binding.GetComponent<SpriteRenderer>();
            var animator = binding.GetComponent<Animator>();
            var sampler = binding.GetComponent<PhaseCombatVfx>();
            Call(binding, "OnEnable");
            try
            {
                if (sampler != null) Call(sampler, "Awake");
                if (animator != null) { animator.Rebind(); animator.Update(0); }
                var matrix = root.transform.localToWorldMatrix;
                var tint = new Color(.3f, .7f, .8f, .42f); visual.color = tint;
                foreach (var frame in art.frames)
                {
                    float age = frame.startSeconds + .0001f;
                    if (animator != null)
                    {
                        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(art.clip);
                        animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, age / clip.length);
                        animator.Update(0);
                    }
                    else if (sampler != null) sampler.Sample(age);
                    else visual.sprite = PreCurseCombatAuthoring.Original(frame);
                    var pair = Get<CursePresentationPalette.Pair[]>(binding, "frames").Single(p => p.pixel == PreCurseCombatAuthoring.Original(frame));
                    Assert.That(visual.sprite, Is.EqualTo(pair.smooth), id + " existing owner frame at " + age);
                    float normalized = animator != null ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0;
                    visual.enabled = false;
                    state.progress.TryAcquirePersistentStoryTrait(Curse);
                    Assert.That(visual.sprite, Is.EqualTo(pair.pixel), "live grant restores the current frame");
                    Assert.That(visual.enabled, Is.False);
                    Assert.That(visual.color, Is.EqualTo(tint));
                    Assert.That(root.transform.localToWorldMatrix, Is.EqualTo(matrix));
                    if (animator != null) Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.EqualTo(normalized));
                    state.progress.ResetProgress();
                    Assert.That(visual.sprite, Is.EqualTo(pair.smooth), "live reset retains phase");
                    visual.enabled = true;
                }
                if (sampler != null) { sampler.Clear(); state.progress.TryAcquirePersistentStoryTrait(Curse); Assert.That(visual.enabled, Is.False); }
            }
            finally { Call(binding, "OnDisable"); Object.DestroyImmediate(root); }
        }
    }

    [TestCaseSource(nameof(CombatIds))]
    public void CombatProjectionWaitsForLoadedStateAndRefreshesEachLease(string id)
    {
        using (var state = new State(false, true))
        {
            var art = CombatArt(id);
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(art.rendererBindings.Single().asset));
            var binding = root.GetComponentInChildren<CurseCombatSpritePresentation>(true);
            var visual = binding.GetComponent<SpriteRenderer>();
            Call(binding, "OnEnable");
            try
            {
                var pair = Get<CursePresentationPalette.Pair[]>(binding, "frames")[0];
                visual.sprite = pair.smooth;
                Assert.That(visual.sprite, Is.EqualTo(pair.smooth), "unknown progress preserves the live frame");
                Set(state.boot, "<IsProgressLoaded>k__BackingField", true);
                CursePresentation.Initialize(state.boot, state.progress);
                Assert.That(visual.sprite, Is.EqualTo(pair.pixel));
                Call(binding, "OnDisable"); root.SetActive(false);
                state.progress.ResetProgress();
                Assert.That(visual.sprite, Is.EqualTo(pair.pixel), "disabled lease is unsubscribed");
                root.SetActive(true); Call(binding, "OnEnable");
                Assert.That(visual.sprite, Is.EqualTo(pair.smooth), "new lease resolves loaded state");
                // A shared source sprite on a different consumer must remain untouched.
                var other = new GameObject("unbound shared sprite", typeof(SpriteRenderer));
                try { other.GetComponent<SpriteRenderer>().sprite = pair.pixel; Assert.That(other.GetComponent<SpriteRenderer>().sprite, Is.EqualTo(pair.pixel)); }
                finally { Object.DestroyImmediate(other); }
            }
            finally { Call(binding, "OnDisable"); Object.DestroyImmediate(root); }
        }
    }
}
