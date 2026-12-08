using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ShaderWarmup : LoadingStep
{
    [SerializeField] private MeshRenderer[] slots;
    [SerializeField] private Material[] extraMaterials;
    [SerializeField] private int framesPerBatch = 2;

    public override string Label => "Compiling shaders";
    public override int Order => 100;

    public override IEnumerator Load()
    {
        HashSet<Material> unique = new(extraMaterials);
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        foreach (Renderer sceneRenderer in root.GetComponentsInChildren<Renderer>(true))
            unique.UnionWith(sceneRenderer.sharedMaterials);
        unique.Remove(null);
        Material[] materials = unique.ToArray();

        for (int start = 0; start < materials.Length; start += slots.Length)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                bool used = start + i < materials.Length;
                slots[i].enabled = used;
                if (used) slots[i].sharedMaterial = materials[start + i];
            }

            Progress = Mathf.Min(1f, (float)(start + slots.Length) / materials.Length);
            for (int frame = 0; frame < framesPerBatch; frame++)
                yield return null;
        }

        foreach (MeshRenderer slot in slots)
            slot.enabled = false;
        Progress = 1f;
    }
}
