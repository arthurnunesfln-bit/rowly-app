using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Linq;

/// <summary>
/// Editor Window para trocar a marca/branding do jogo antes do build.
/// Menu: Rowly > Brand Switcher
/// </summary>
public class BrandSwitcher : EditorWindow
{
    private BrandConfig selectedBrand;
    private BrandConfig[] availableBrands;
    private Vector2 scrollPosition;
    
    // Referências dos objetos que serão modificados
    private const string AVATAR_SELECTION_SCENE = "3.AvatarSelectionScene";
    private const string CHALLENGE_SELECTION_SCENE = "4.1.ChallengeSelectionScene";
    private const string GAME_SCENE = "5.GameScene";
    
    [MenuItem("Rowly/Brand Switcher")]
    public static void OpenWindow()
    {
        var window = GetWindow<BrandSwitcher>("Brand Switcher");
        window.minSize = new Vector2(400, 500);
        window.Show();
    }
    
    private void OnEnable()
    {
        LoadAvailableBrands();
    }
    
    private void LoadAvailableBrands()
    {
        // Busca todos os BrandConfig assets no projeto
        string[] guids = AssetDatabase.FindAssets("t:BrandConfig");
        availableBrands = guids
            .Select(guid => AssetDatabase.LoadAssetAtPath<BrandConfig>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(brand => brand != null)
            .OrderBy(brand => brand.brandName)
            .ToArray();
    }
    
    private void OnGUI()
    {
        EditorGUILayout.Space(10);
        
        // Header
        GUILayout.Label("Brand Switcher", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Troca sprites e materiais do jogo de acordo com a marca/academia selecionada.\n" +
            "Use antes de fazer o build para a marca específica.",
            MessageType.Info
        );
        
        EditorGUILayout.Space(10);
        
        // Seleção de marca
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Marca Ativa:", GUILayout.Width(100));
        selectedBrand = (BrandConfig)EditorGUILayout.ObjectField(selectedBrand, typeof(BrandConfig), false);
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(5);
        
        // Botão refresh
        if (GUILayout.Button("🔄 Atualizar Lista de Marcas", GUILayout.Height(25)))
        {
            LoadAvailableBrands();
        }
        
        EditorGUILayout.Space(10);
        
        // Lista de marcas disponíveis
        if (availableBrands != null && availableBrands.Length > 0)
        {
            EditorGUILayout.LabelField("Marcas Disponíveis:", EditorStyles.boldLabel);
            
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(150));
            
            foreach (var brand in availableBrands)
            {
                EditorGUILayout.BeginHorizontal("box");
                
                EditorGUILayout.LabelField(brand.brandName, GUILayout.Width(150));
                
                if (GUILayout.Button("Selecionar", GUILayout.Width(80)))
                {
                    selectedBrand = brand;
                }
                
                if (GUILayout.Button("Editar", GUILayout.Width(60)))
                {
                    Selection.activeObject = brand;
                    EditorGUIUtility.PingObject(brand);
                }
                
                EditorGUILayout.EndHorizontal();
            }
            
            EditorGUILayout.EndScrollView();
        }
        else
        {
            EditorGUILayout.HelpBox(
                "Nenhuma marca encontrada.\n\n" +
                "Crie uma marca em: Assets > Create > Rowly > Brand Config",
                MessageType.Warning
            );
        }
        
        EditorGUILayout.Space(15);
        
        // Preview da marca selecionada
        if (selectedBrand != null)
        {
            EditorGUILayout.LabelField("Preview da Marca:", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField($"Nome: {selectedBrand.brandName}", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);
            
            DrawAssetPreview("Avatar Selection (Male)", selectedBrand.avatarSelectionMaleSprite);
            DrawAssetPreview("Avatar Selection (Female)", selectedBrand.avatarSelectionFemaleSprite);
            DrawAssetPreview("Challenge Selection (Male)", selectedBrand.challengeSelectionMaleSprite);
            DrawAssetPreview("Challenge Selection (Female)", selectedBrand.challengeSelectionFemaleSprite);
            DrawAssetPreview("Male Shirt Material", selectedBrand.maleShirtMaterial);
            DrawAssetPreview("Female Shirt Material", selectedBrand.femaleShirtMaterial);
            DrawAssetPreview("Boat Material", selectedBrand.boatMaterial);
            DrawAssetPreview("Pyramid Boat Material", selectedBrand.pyramidBoatMaterial);
            DrawAssetPreview("Checkpoint Material", selectedBrand.checkpointMaterial);
            
            EditorGUILayout.EndVertical();
        }
        
        EditorGUILayout.Space(15);
        
        // Botão Apply
        GUI.enabled = selectedBrand != null;
        
        if (GUILayout.Button("✅ APLICAR MARCA", GUILayout.Height(40)))
        {
            if (EditorUtility.DisplayDialog(
                "Aplicar Marca",
                $"Tem certeza que deseja aplicar a marca '{selectedBrand.brandName}'?\n\n" +
                "Isso irá modificar sprites e materiais nas cenas.\n" +
                "Certifique-se de ter salvo ou commitado suas alterações!",
                "Sim, Aplicar",
                "Cancelar"))
            {
                ApplyBrand(selectedBrand);
            }
        }
        
        GUI.enabled = true;
        
        EditorGUILayout.Space(10);
        
        // Footer
        EditorGUILayout.HelpBox(
            "⚠️ IMPORTANTE: Salve ou commite suas cenas antes de aplicar!\n" +
            "💾 Após aplicar, salve as cenas modificadas.",
            MessageType.Warning
        );
    }
    
    private void DrawAssetPreview(string label, Object asset)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(200));
        
        if (asset != null)
        {
            EditorGUILayout.LabelField($"✅ {asset.name}", EditorStyles.miniLabel);
        }
        else
        {
            EditorGUILayout.LabelField("❌ Não configurado", EditorStyles.miniLabel);
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    private void ApplyBrand(BrandConfig brand)
    {
        Debug.Log($"[BrandSwitcher] Aplicando marca: {brand.brandName}");
        
        int changesCount = 0;
        
        // Aplicar em Avatar Selection Scene
        changesCount += ApplyToAvatarSelectionScene(brand);
        
        // Aplicar em Challenge Selection Scene
        changesCount += ApplyToChallengeSelectionScene(brand);
        
        // Aplicar em Game Scene
        changesCount += ApplyToGameScene(brand);
        
        AssetDatabase.SaveAssets();
        
        EditorUtility.DisplayDialog(
            "Marca Aplicada",
            $"Marca '{brand.brandName}' aplicada com sucesso!\n\n" +
            $"Total de alterações: {changesCount}\n\n" +
            "Não esqueça de salvar as cenas modificadas!",
            "OK"
        );
        
        Debug.Log($"[BrandSwitcher] ✅ Marca '{brand.brandName}' aplicada! ({changesCount} alterações)");
    }
    
    private int ApplyToAvatarSelectionScene(BrandConfig brand)
    {
        int changes = 0;
        
        // Buscar cena no projeto
        string scenePath = FindScenePath(AVATAR_SELECTION_SCENE);
        if (string.IsNullOrEmpty(scenePath))
        {
            Debug.LogWarning($"[BrandSwitcher] Cena '{AVATAR_SELECTION_SCENE}' não encontrada!");
            return 0;
        }
        
        // Abrir cena
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        
        // Buscar objetos com Image component que tenham "brand" no nome
        foreach (var rootObj in scene.GetRootGameObjects())
        {
            var images = rootObj.GetComponentsInChildren<Image>(true);
            
            foreach (var img in images)
            {
                string objName = img.name.ToLower();
                
                // ✅ SEGURO: Só objetos com "brand" no nome
                if (!objName.Contains("brand")) continue;
                
                // Trocar sprite masculino (UI)
                if (brand.avatarSelectionMaleSprite != null && 
                    objName.Contains("male") && 
                    objName.Contains("ui"))
                {
                    img.sprite = brand.avatarSelectionMaleSprite;
                    EditorUtility.SetDirty(img);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Avatar UI Male: {img.name}");
                }
                
                // Trocar sprite feminino (UI)
                if (brand.avatarSelectionFemaleSprite != null && 
                    objName.Contains("female") && 
                    objName.Contains("ui"))
                {
                    img.sprite = brand.avatarSelectionFemaleSprite;
                    EditorUtility.SetDirty(img);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Avatar UI Female: {img.name}");
                }
            }
        }
        
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        
        return changes;
    }
    
    private int ApplyToChallengeSelectionScene(BrandConfig brand)
    {
        int changes = 0;
        
        string scenePath = FindScenePath(CHALLENGE_SELECTION_SCENE);
        if (string.IsNullOrEmpty(scenePath))
        {
            Debug.LogWarning($"[BrandSwitcher] Cena '{CHALLENGE_SELECTION_SCENE}' não encontrada!");
            return 0;
        }
        
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        
        foreach (var rootObj in scene.GetRootGameObjects())
        {
            var images = rootObj.GetComponentsInChildren<Image>(true);
            
            foreach (var img in images)
            {
                string objName = img.name.ToLower();
                
                // ✅ SEGURO: Só objetos com "brand" no nome
                if (!objName.Contains("brand")) continue;
                
                if (brand.challengeSelectionMaleSprite != null && 
                    objName.Contains("male") && 
                    objName.Contains("ui"))
                {
                    img.sprite = brand.challengeSelectionMaleSprite;
                    EditorUtility.SetDirty(img);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Challenge UI Male: {img.name}");
                }
                
                if (brand.challengeSelectionFemaleSprite != null && 
                    objName.Contains("female") && 
                    objName.Contains("ui"))
                {
                    img.sprite = brand.challengeSelectionFemaleSprite;
                    EditorUtility.SetDirty(img);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Challenge UI Female: {img.name}");
                }
            }
        }
        
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        
        return changes;
    }
    
    private int ApplyToGameScene(BrandConfig brand)
    {
        int changes = 0;
        
        string scenePath = FindScenePath(GAME_SCENE);
        if (string.IsNullOrEmpty(scenePath))
        {
            Debug.LogWarning($"[BrandSwitcher] Cena '{GAME_SCENE}' não encontrada!");
            return 0;
        }
        
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        
        foreach (var rootObj in scene.GetRootGameObjects())
        {
            var renderers = rootObj.GetComponentsInChildren<Renderer>(true);
            
            foreach (var renderer in renderers)
            {
                string objName = renderer.name.ToLower();
                
                // ✅ SEGURO: Só objetos com "brand" no nome
                if (!objName.Contains("brand")) continue;
                
                // Trocar material do personagem masculino (3D)
                if (brand.maleShirtMaterial != null && 
                    objName.Contains("male") && 
                    objName.Contains("3d"))
                {
                    renderer.sharedMaterial = brand.maleShirtMaterial;
                    EditorUtility.SetDirty(renderer);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Male 3D: {renderer.name}");
                }
                
                // Trocar material do personagem feminino (3D - tops/legs/shirt)
                if (brand.femaleShirtMaterial != null && 
                    objName.Contains("female") && 
                    objName.Contains("3d"))
                {
                    renderer.sharedMaterial = brand.femaleShirtMaterial;
                    EditorUtility.SetDirty(renderer);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Female 3D: {renderer.name}");
                }
                
                // Trocar material do barco (3D)
                if (brand.boatMaterial != null && 
                    objName.Contains("boat") && 
                    objName.Contains("3d"))
                {
                    renderer.sharedMaterial = brand.boatMaterial;
                    EditorUtility.SetDirty(renderer);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Boat 3D: {renderer.name}");
                }
                
                // Trocar material das boias pyramid (3D)
                if (brand.pyramidBoatMaterial != null && 
                    objName.Contains("pyramid") && 
                    objName.Contains("3d"))
                {
                    renderer.sharedMaterial = brand.pyramidBoatMaterial;
                    EditorUtility.SetDirty(renderer);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Pyramid 3D: {renderer.name}");
                }
                
                // Trocar material do checkpoint (3D)
                if (brand.checkpointMaterial != null && 
                    objName.Contains("checkpoint") && 
                    objName.Contains("3d"))
                {
                    renderer.sharedMaterial = brand.checkpointMaterial;
                    EditorUtility.SetDirty(renderer);
                    changes++;
                    Debug.Log($"[BrandSwitcher] ✅ Checkpoint 3D: {renderer.name}");
                }
            }
        }
        
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        
        return changes;
    }
    
    private string FindScenePath(string sceneName)
    {
        string[] guids = AssetDatabase.FindAssets($"t:Scene {sceneName}");
        
        if (guids.Length == 0)
            return null;
        
        return AssetDatabase.GUIDToAssetPath(guids[0]);
    }
}

