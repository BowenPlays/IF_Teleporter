using IF_Teleporter;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Nautilus.Utility;
using UWE;

namespace IF_Teleporter.Buildables;

/*public class TeleporterBehavior : MonoBehaviour
{
    private void Start()
    {
        
        if (transform.parent != null)
        {
            // Find the child object by name under the parent
            Transform childTransform = transform.parent.Find("Precursor_Mountain_Teleporter_ToFloatingIsland(Clone)");

            // Check if the child exists and get its PrecursorTeleporter component
            PrecursorTeleporter teleporter2 = childTransform?.GetComponent<PrecursorTeleporter>();

            if (teleporter2 != null)
            {
                Plugin.LogDebug($"Destroying duplicate teleporter: {teleporter2.teleporterIdentifier}");
                Destroy(teleporter2);
            }
            else
            {
                Plugin.LogWarning("PrecursorTeleporter component not found or child does not exist.");
            }
        }
        else
        {
            Plugin.LogWarning("Parent is null. Cannot search for child.");
        }
        // This will run for each teleporter instance
        IF_Teleporter.Plugin.LogDebug($"Teleporter {name} initialized at position {transform.position}");
    }
}*/

public static class BuildableTeleporter1
{
    private static Vector3 GetCumulativeLocalPosition(Transform transform)
    {
        Vector3 cumulativePosition = Vector3.zero;

        // Traverse the hierarchy upward, adding each parent's local position
        while (transform.parent != null)
        {
            cumulativePosition += transform.parent.localPosition;
            transform = transform.parent;
        }

        return cumulativePosition;
    }
    public static void PrintHierarchy(GameObject gameObject, int depth = 0)
    {
        if (gameObject == null) return;

        // Indent based on depth
        string indent = new string('-', depth * 2);
        //Plugin.LogDebug($"{indent}{gameObject.name}");

        // Recursively print children
        foreach (Transform child in gameObject.transform)
        {
            PrintHierarchy(child.gameObject, depth + 1);
        }
    }
    public static PrefabInfo Info { get; } = PrefabInfo.WithTechType("IF_Teleporter", "Teleporter", "Reverse Engineered Teleporter.")
        .WithIcon(SpriteManager.Get(TechType.PrecursorKey_Purple));
     public static void MeshCopy(GameObject copyFrom, GameObject copyTo)
    {


        try
        {
            
            var skinnedMeshRenderers = copyFrom.GetComponentsInChildren<SkinnedMeshRenderer>();

            List<SkinnedMeshRenderer> SkinnedMeshRenderers = new List<SkinnedMeshRenderer>(copyFrom.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            foreach (var renderer in SkinnedMeshRenderers)
            {
                Mesh mesh = renderer.sharedMesh;
                if (mesh != null)
                {
                    GameObject newMeshObject = new GameObject(renderer.name);

                    // Add the MeshFilter and assign the mesh
                    MeshFilter newMeshFilter = newMeshObject.AddComponent<MeshFilter>();
                    newMeshFilter.sharedMesh = mesh;

                    // Add a new MeshRenderer and copy the materials from the SkinnedMeshRenderer
                    MeshRenderer newRenderer = newMeshObject.AddComponent<MeshRenderer>();
                    newRenderer.sharedMaterials = renderer.sharedMaterials;

                    // Get cumulative local position
                    Vector3 cumulativePosition = renderer.transform.localPosition + GetCumulativeLocalPosition(renderer.transform);

                    // Set the parent to the target container
                    newMeshObject.transform.SetParent(copyTo.transform, false);

                    // Apply cumulative position
                    newMeshObject.transform.localPosition = cumulativePosition;

                    // Preserve local rotation and scale
                    newMeshObject.transform.localRotation = renderer.transform.localRotation;
                    newMeshObject.transform.localScale = renderer.transform.localScale;

                    //Plugin.LogDebug($"Copied skinned mesh: {mesh.name}, adjusted position: {newMeshObject.transform.localPosition}.");
                }
                else
                {
                    Plugin.LogError($"SkinnedMeshRenderer {renderer.name} does not have a sharedMesh.");
                }
            }
            
            // Copy Meshes
            List<MeshFilter> meshFilters = new List<MeshFilter>(copyFrom.GetComponentsInChildren<MeshFilter>(true));
            foreach (var meshFilter in meshFilters)
            {
                // Get the mesh from the current MeshFilter
                Mesh mesh = meshFilter.sharedMesh;
                if (mesh != null)
                {
                    // Create a new GameObject for this mesh
                    GameObject newMeshObject = new GameObject(meshFilter.name);

                    // Add the MeshFilter and assign the mesh
                    MeshFilter newMeshFilter = newMeshObject.AddComponent<MeshFilter>();
                    newMeshFilter.sharedMesh = mesh;

                    // Copy the MeshRenderer (if it exists)
                    MeshRenderer oldRenderer = meshFilter.GetComponent<MeshRenderer>();
                    if (oldRenderer != null)
                    {
                        MeshRenderer newRenderer = newMeshObject.AddComponent<MeshRenderer>();
                        newRenderer.sharedMaterials = oldRenderer.sharedMaterials; // Copy materials
                    }

                    // Set the parent to the target container
                    newMeshObject.transform.SetParent(copyTo.transform, false);

                    // Optionally set the position/rotation/scale to match the original
                    newMeshObject.transform.localPosition = meshFilter.transform.localPosition;
                    newMeshObject.transform.localRotation = meshFilter.transform.localRotation;
                    newMeshObject.transform.localScale = meshFilter.transform.localScale;
                    //Plugin.LogDebug($"Copied mesh: {mesh.name} to target container.");
                }
            }

            // Copy Colliders
            List<Collider> colliders = new List<Collider>(copyFrom.GetComponentsInChildren<Collider>(true));
            foreach (var collider in colliders)
            {
                
                var colliderBlacklist = new List<string> { "WarpCollider", "DenyBuilding" };

                if (colliderBlacklist.Contains(collider.name))
                {
                    
                    //Plugin.LogDebug($"Collider {collider.name} is in the blacklist.");
                    return;
                }
                
                // Create a new GameObject for this collider
                GameObject newColliderObject = new GameObject(collider.name);

                // Add the corresponding collider type
                if (collider is MeshCollider meshCollider)
                {
                    MeshCollider newCollider = newColliderObject.AddComponent<MeshCollider>();
                    newCollider.sharedMesh = meshCollider.sharedMesh;
                    newCollider.convex = meshCollider.convex;
                }
                else if (collider is BoxCollider boxCollider)
                {
                    BoxCollider newCollider = newColliderObject.AddComponent<BoxCollider>();
                    newCollider.center = boxCollider.center;
                    newCollider.size = boxCollider.size;
                }
                else if (collider is SphereCollider sphereCollider)
                {
                    SphereCollider newCollider = newColliderObject.AddComponent<SphereCollider>();
                    newCollider.center = sphereCollider.center;
                    newCollider.radius = sphereCollider.radius;
                }
                else if (collider is CapsuleCollider capsuleCollider)
                {
                    CapsuleCollider newCollider = newColliderObject.AddComponent<CapsuleCollider>();
                    newCollider.center = capsuleCollider.center;
                    newCollider.radius = capsuleCollider.radius;
                    newCollider.height = capsuleCollider.height;
                    newCollider.direction = capsuleCollider.direction;
                }
                // Add more collider types as needed

                // Set the parent to the target container
                newColliderObject.transform.SetParent(copyTo.transform, false);

                // Optionally set the position/rotation/scale to match the original
                newColliderObject.transform.localPosition = collider.transform.localPosition;
                newColliderObject.transform.localRotation = collider.transform.localRotation;
                newColliderObject.transform.localScale = collider.transform.localScale;

                //Plugin.LogDebug($"Copied collider: {collider.name} to target container.");
            }

            //Plugin.LogDebug("Components copied successfully.");
        }
        finally
        {
            // Destroy the temporary instance

            //Plugin.LogDebug("Temporary object destroyed.");
        }
    }

    
    private static IEnumerator ModifyTeleporterPrefabAsync(GameObject obj)
    {
        // Log the beginning of the modification process
        //Plugin.LogDebug("Modifying teleporter prefab...");
        PrintHierarchy(obj);
        // Fetch the outline prefab using IPrefabRequest
        var prefabRequest = PrefabDatabase.GetPrefabAsync("4ff6ffcc-1806-4f28-a200-0b94e4ffc41c");
        yield return prefabRequest;

        // Ensure the prefab was successfully retrieved
        if (!prefabRequest.TryGetPrefab(out var outlinePrefab))
        {
            Plugin.LogError("Failed to load outline prefab.");
            yield break;
        }
        GameObject ContructionContainer = new GameObject("ContructionContainer");
        ContructionContainer.SetActive(false);
        var activationTerminal = obj.transform.Find("Precursor_Teleporter_Activation_Terminal");
        if (activationTerminal == null)
        {
            Plugin.LogError("Teleporter prefab missing activation terminal.");
            Object.Destroy(ContructionContainer);
            yield break;
        }
        GameObject model = activationTerminal.gameObject;
        ContructionContainer.transform.SetParent(obj.transform, false);
        //GameObject outlineInstance = Object.Instantiate(outlinePrefab, obj.transform);
        
        GameObject outlineInstance = Object.Instantiate(outlinePrefab);
        outlineInstance.SetActive(false);
        outlineInstance.transform.localPosition = Vector3.zero;
        outlineInstance.transform.localRotation = Quaternion.identity;
        MeshCopy(outlineInstance, ContructionContainer);
        Object.Destroy(outlineInstance);

        GameObject modelCopy =  Object.Instantiate(model);
        modelCopy.SetActive(false);
        //modelCopy.transform.localPosition = Vector3.zero;
        //modelCopy.transform.localRotation = Quaternion.identity;
        MeshCopy(modelCopy, ContructionContainer);
        Object.Destroy(modelCopy);
        
        ConstructableFlags constructableFlags = ConstructableFlags.Outside | ConstructableFlags.Rotatable | ConstructableFlags.Ground | ConstructableFlags.Submarine;
        
        //GameObject placeholder = obj.transform.GetChild(4).gameObject;

        //outlineInstance.transform.localPosition = placeholder.transform.localPosition;
        //outlineInstance.transform.localRotation = placeholder.transform.localRotation;
        //outlineInstance.transform.GetChild(0).SetParent(ContructionContainer.transform, false);
        
        Constructable constructable2;
        constructable2 = PrefabUtils.AddConstructable(obj, Info.TechType, constructableFlags, ContructionContainer);
        constructable2.constructedAmount = 0f;  
        constructable2.allowedOnWall = false;  
        constructable2.alignWithSurface = true; 
        constructable2.allowedUnderwater = true;
        constructable2.placeDefaultDistance = 20f; 
        constructable2.placeMinDistance = 10f; 
        constructable2.placeMaxDistance = 50f; 
        constructable2.allowedOnCeiling = false; 
        constructable2.allowedOnConstructables = false; 
        //model.AddComponent<ConstructableWatcher>().Initialize(constructable2);
        //obj.AddComponent<ConstructableWatcher>().Initialize(constructable2);
        
        
        //obj = ContructionContainer;
        //obj.AddComponent<TeleporterBehavior>();
        obj.SetActive(false);
    }
    
    public static void Register()
    {
        CloneTemplate teleporterClone = new CloneTemplate(Info, "63e69987-7d34-41f0-aab9-1187ea06e740");

        // Define ModifyPrefabAsync to load and modify the prefab asynchronously
        teleporterClone.ModifyPrefabAsync = ModifyTeleporterPrefabAsync;

        //Plugin.LogDebug("Teleporter prefab modified successfully.");
        
        // Register the prefab
        CustomPrefab prefab = new CustomPrefab(Info);
        prefab.SetGameObject(teleporterClone);
        prefab.SetUnlock(TechType.PrecursorTeleporter)
            .WithPdaGroupCategory(TechGroup.ExteriorModules, TechCategory.ExteriorModule);
        
        //prefab.SetPdaGroupCategory(TechGroup.ExteriorModules, TechCategory.ExteriorModule);
        prefab.SetRecipe(new RecipeData
        {
            craftAmount = 1,
            Ingredients =
            {
                new Ingredient(TechType.Titanium, 2),
                new Ingredient(TechType.CopperWire, 2),
            },
        }).WithCraftingTime(6.0f);

        prefab.Register();

        Plugin.LogDebug("Teleporter registered.");

    }


}
