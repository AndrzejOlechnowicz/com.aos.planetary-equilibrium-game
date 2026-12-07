using CodependantModules.Simulation;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public static class SaveManager
{
    public static Action SaveCompleted;

    public static async Task SaveAsync(Texture2D planetTexture, ModuleRegistry registry, SystemState planetState, 
        ScoreManager scoreManager, byte[] thumbnailData, string slotName = "Test_Slot")
    {
        await SaveAllAsync(planetTexture, registry, planetState, scoreManager, thumbnailData, slotName);

        SaveCompleted?.Invoke();
    }

    private static async Task<bool> SaveAllAsync(Texture2D texture, ModuleRegistry registry, SystemState state,
        ScoreManager scoreManager, byte[] thumbnailData, string slotName, CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Ops requiring main thread
            byte[] pngBytes = texture.EncodeToPNG();

            var saveData = new PlanetSaveData
            {
                RegistrySave = new ModuleRegistrySave
                {
                    displayNames = registry.GetModuleIds()
                },
                PlanetState = new SystemStateSave(state),
                Score = scoreManager.Score,
                EqPoints = scoreManager.EQPoints
            };

            var saveMetadata = new SaveMetadata
            {
                WorldName = slotName,
                Date = DateTime.UtcNow.ToString("o"), // Safe format, non-system dependant
                Version = "demo",
                Thumbnail = thumbnailData, 
            };

            // Json serailization
            string saveDataJson = JsonUtility.ToJson(saveData, true);
            string saveMetadataJson = JsonUtility.ToJson(saveMetadata, true);

            // 2. Prepare the folder
            string slotFolder = GetSlotFolder(slotName);
            Directory.CreateDirectory(slotFolder);

            // 3. Save temp files first, in parallel
            string texPath = GetTextureFile(slotName);
            string savePath = GetSaveFile(slotName);
            string metaPath = GetMetadataFile(slotName);

            await Task.WhenAll(
                File.WriteAllBytesAsync(texPath + ".tmp", pngBytes, cancellationToken),
                File.WriteAllTextAsync(savePath + ".tmp", saveDataJson, cancellationToken),
                File.WriteAllTextAsync(metaPath + ".tmp", saveMetadataJson, cancellationToken)
            );

            // 4. Atomic file swapping (guarantees no damage to old save mid-write)
            ReplaceFile(texPath + ".tmp", texPath);
            ReplaceFile(savePath + ".tmp", savePath);
            ReplaceFile(metaPath + ".tmp", metaPath);

            return true;
        }
        catch (OperationCanceledException)
        {
            Debug.LogWarning($"Saving slot: '{slotName}' was canceled.");
            return false;
        }
        catch (UnauthorizedAccessException ex)
        {
            Debug.LogError($"No authorization to save at: '{slotName}': {ex.Message}");
            return false;
        }
        catch (IOException ex)
        {
            // Example: no disc space, or the file opened somewhere else
            Debug.LogError($"Drive error during save of: '{slotName}': {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            // Every other, for example: NullReferenceException
            Debug.LogError($"Unexpected error, during save of'{slotName}': {ex}");
            return false;
        }
    }

    public static async Task<LoadedPlanet> LoadAsync(string slotName = "Test_Slot")
    {
        string textureFile = GetTextureFile(slotName);
        string saveFile = GetSaveFile(slotName);
        string metadataFile = GetMetadataFile(slotName);

        if (!File.Exists(textureFile) || !File.Exists(saveFile) || !File.Exists(metadataFile))
            return null;

        try
        {
            Task<byte[]> textureTask = File.ReadAllBytesAsync(textureFile);
            Task<string> saveTask = File.ReadAllTextAsync(saveFile);
            Task<string> metadataTask = File.ReadAllTextAsync(metadataFile);

            await Task.WhenAll(textureTask, saveTask, metadataTask);

            byte[] textureBytes = textureTask.Result;
            string saveString = saveTask.Result;
            string metadataString = metadataTask.Result;

            PlanetSaveData planetData = JsonUtility.FromJson<PlanetSaveData>(saveString);

            SaveMetadata saveMetadata = JsonUtility.FromJson<SaveMetadata>(metadataString);

            Texture2D texture = new Texture2D(2, 2);

            if (!texture.LoadImage(textureBytes))
                return null;

            List<IModuleConfig> modules = new();

            foreach (string moduleName in planetData.RegistrySave.displayNames)
            {
                var loadOp = Resources.LoadAsync<ScriptableObject>(moduleName);
                
                await loadOp;

                if (loadOp.asset is IModuleConfig module)
                    modules.Add(module);
                else
                    Debug.LogWarning($"Module '{moduleName}' not found.");
            }

            return new LoadedPlanet
            {
                Texture = texture,
                Modules = modules,
                State = new SystemState(
                    planetData.PlanetState.Values, 
                    planetData.PlanetState.Time,
                    planetData.PlanetState.DeltaTime,
                    planetData.PlanetState.Step),
                Metadata = saveMetadata,
                Score = planetData.Score,
                EqPoints = planetData.EqPoints
            };
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return null;
        }
    }

    public static string[] GetSlots()
    {
        if (!Directory.Exists(SavesFolder))
            return Array.Empty<string>();

        return Directory.GetDirectories(SavesFolder)
            .Select(Path.GetFileName)
            .ToArray();
    }

    public static SaveMetadata[] GetSlotsMeta()
    {
        string[] slots = GetSlots();
        List<SaveMetadata> result = new List<SaveMetadata>();

        for (int i = 0; i < slots.Length; i++)
        {
            string slot = slots[i];
            string metadataFile = GetMetadataFile(slot);

            try
            {
                string metadataString = File.ReadAllText(metadataFile);
                SaveMetadata saveMetadata = JsonUtility.FromJson<SaveMetadata>(metadataString);

                if (saveMetadata != null)
                {
                    result.Add(saveMetadata);
                }
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
        }

        // Sort newest first by parsing the ISO string into a DateTime
        return result
            .OrderByDescending(meta =>
                DateTime.TryParse(meta.Date, null, DateTimeStyles.RoundtripKind, out DateTime dt)
                    ? dt
                    : DateTime.MinValue)
            .ToArray();
    }

    private static string SavesFolder =>
        Path.Combine(Application.persistentDataPath, "Saves");

    private static string GetSlotFolder(string slotName) =>
        Path.Combine(SavesFolder, slotName);

    private static string GetSaveFile(string slotName) =>
        Path.Combine(GetSlotFolder(slotName), "save.json");

    private static string GetTextureFile(string slotName) =>
        Path.Combine(GetSlotFolder(slotName), "planet.png");

    private static string GetMetadataFile(string slotName) =>
        Path.Combine(GetSlotFolder(slotName), "metadata.json");

    private static void ReplaceFile(string tempPath, string targetPath)
    {
        if (File.Exists(targetPath))
        {
            // Atomically replaces the destination file with a temporary file (backup: null)
            File.Replace(tempPath, targetPath, null);
        }
        else
        {
            // If it's a first time save to this slot, just change the name
            File.Move(tempPath, targetPath);
        }
    }

}

[Serializable]
public class ModuleRegistrySave
{
    public string[] displayNames;
}

[Serializable]
public class SystemStateSave
{
    public float[] Values;
    public double Time;
    public float DeltaTime;
    public int Step;

    public SystemStateSave(SystemState state)
    {
        Values = new float[state.Length];
        for(int i = 0; i < state.Length; i++)
        {
            Values[i] = state.Get(i);
        }
        Time = state.Time; 
        DeltaTime = state.DeltaTime; 
        Step = state.Step;
    }
}

[Serializable]
public class PlanetSaveData
{
    public readonly int version = 1;

    public ModuleRegistrySave RegistrySave;
    public SystemStateSave PlanetState;

    public float Score;
    public float EqPoints;
}

[Serializable]
public class SaveMetadata
{
    public string WorldName;
    public string Date;
    public string Version;
    public byte[] Thumbnail;
}

[Serializable]
public class LoadedPlanet
{
    public Texture2D Texture;
    public List<IModuleConfig> Modules;
    public SystemState State;
    public SaveMetadata Metadata;

    public float Score;
    public float EqPoints;
}
