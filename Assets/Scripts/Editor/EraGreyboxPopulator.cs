using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EraGreyboxPopulator
{
    private const string PrefabPath = "Assets/Prefabs/PF_ApartmentShell.prefab";
    private const string MatFolder = "Assets/Materials/Greybox";

    [MenuItem("Tools/Time Detective/Populate Active Era Scene")]
    public static void PopulateActiveEra()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != "Era_2024" && sceneName != "Era_2006" && sceneName != "Era_2016" && sceneName != "Era_2004")
        {
            EditorUtility.DisplayDialog("Open an Era Scene First",
                $"Active scene is '{sceneName}'.\nOpen Era_2024, Era_2006, Era_2016, or Era_2004 before running this tool.", "OK");
            return;
        }

        int evidenceLayer = LayerMask.NameToLayer("Evidence");
        if (evidenceLayer == -1)
        {
            EditorUtility.DisplayDialog("Missing Layer", "Create a User Layer named 'Evidence' first.", "OK");
            return;
        }

        // Clear previous objects in this era scene so re-running stays clean
        foreach (GameObject rootObj in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Undo.DestroyObjectImmediate(rootObj);
        }

        GameObject archRoot = CreateFolder("--- ARCHITECTURE ---");
        GameObject lightRoot = CreateFolder("--- LIGHTING ---");
        GameObject furnRoot = CreateFolder("--- FURNITURE & PROPS ---");
        GameObject clueRoot = CreateFolder("--- CLUES & PUZZLES ---");

        // Spawn shared PF_ApartmentShell
        GameObject shellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (shellPrefab != null)
        {
            GameObject shell = (GameObject)PrefabUtility.InstantiatePrefab(shellPrefab);
            shell.transform.SetParent(archRoot.transform, false);
            shell.transform.position = Vector3.zero;
        }
        else
        {
            Debug.LogWarning($"[EraGreyboxPopulator] Could not find {PrefabPath}. Create the prefab in Step 1 first!");
        }

        // Shared non-clue plumbing fixtures (identical positions across all 4 eras)
        Material fixtureMat = GetOrCreateMat("Mat_Fixture", new Color(0.88f, 0.90f, 0.92f));
        Material counterMat = GetOrCreateMat("Mat_Counter", new Color(0.45f, 0.42f, 0.38f));
        MakeProp("Kitchen_Counter", furnRoot.transform, new Vector3(4.5f, 0.45f, 4.45f), new Vector3(2.8f, 0.9f, 0.8f), counterMat);
        MakeProp("Bathroom_Tub", furnRoot.transform, new Vector3(-1.35f, 0.3f, -3.2f), new Vector3(0.85f, 0.6f, 1.8f), fixtureMat);
        MakeProp("Bathroom_Toilet", furnRoot.transform, new Vector3(0.45f, 0.35f, -4.45f), new Vector3(0.5f, 0.7f, 0.65f), fixtureMat);

        switch (sceneName)
        {
            case "Era_2024": Populate2024(lightRoot.transform, furnRoot.transform, clueRoot.transform, evidenceLayer); break;
            case "Era_2006": Populate2006(lightRoot.transform, furnRoot.transform, clueRoot.transform, evidenceLayer); break;
            case "Era_2016": Populate2016(lightRoot.transform, furnRoot.transform, clueRoot.transform, evidenceLayer); break;
            case "Era_2004": Populate2004(lightRoot.transform, furnRoot.transform, clueRoot.transform, evidenceLayer); break;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log($"[EraGreyboxPopulator] Successfully populated {sceneName}! Press Ctrl+S to save.");
    }

    // ==================== ERA 2024 (15 CLUES) ====================
    static void Populate2024(Transform lights, Transform furn, Transform clues, int evLayer)
    {
        AddEraLighting(lights, new Color(0.80f, 0.87f, 0.96f), 2.4f); // Cold present-day noir

        Material woodMat = GetOrCreateMat("Mat_WoodDark", new Color(0.28f, 0.21f, 0.16f));
        Material metalMat = GetOrCreateMat("Mat_Metal", new Color(0.32f, 0.35f, 0.38f));
        Material clueMat = GetOrCreateMat("Mat_Clue2024", new Color(0.25f, 0.60f, 0.85f));
        Material bloodMat = GetOrCreateMat("Mat_Blood", new Color(0.65f, 0.08f, 0.08f));
        Material docMat = GetOrCreateMat("Mat_Document", new Color(0.95f, 0.92f, 0.80f));

        // 2024 Furniture Layout (PI's sparse hideout)
        MakeProp("Entry_ConsoleTable", furn, new Vector3(-5.3f, 0.42f, -2.5f), new Vector3(0.7f, 0.84f, 1.4f), woodMat);
        MakeProp("Kitchen_Table", furn, new Vector3(3.9f, 0.42f, 2.8f), new Vector3(1.8f, 0.84f, 1.0f), woodMat);
        MakeProp("Kitchen_TrashBin", furn, new Vector3(2.1f, 0.28f, 4.35f), new Vector3(0.45f, 0.56f, 0.45f), metalMat);
        MakeProp("Bedroom_PIDesk", furn, new Vector3(3.8f, 0.42f, -0.35f), new Vector3(2.2f, 0.84f, 0.85f), woodMat);
        MakeProp("Bedroom_Bookshelf", furn, new Vector3(2.3f, 0.95f, -4.55f), new Vector3(1.2f, 1.9f, 0.45f), woodMat);
        MakeProp("Bedroom_MonitorStand", furn, new Vector3(3.8f, 0.92f, -0.35f), new Vector3(1.2f, 0.12f, 0.4f), metalMat);

        // Living Room — Grandfather Clock & Blood Trail
        MakePhotoClue("Clue_24_01_ClockScratches", clues, new Vector3(-1.5f, 1.45f, 4.22f), new Vector3(0.52f, 0.35f, 0.12f), clueMat, evLayer, "24_01", "Old Clock Scratches ('2006')");
        MakePhotoClue("Clue_24_02_BrokenGlass", clues, new Vector3(-1.5f, 0.04f, 3.85f), new Vector3(0.55f, 0.06f, 0.45f), clueMat, evLayer, "24_02", "Broken Clock Glass");
        MakePhotoClue("Clue_24_03_BloodDrippings", clues, new Vector3(0.2f, 0.03f, 3.1f), new Vector3(0.9f, 0.04f, 0.3f), bloodMat, evLayer, "24_03", "Blood Drippings");

        // Kitchen — Tissues & PI's Photo Sets
        MakePhotoClue("Clue_24_04_BloodyTissues", clues, new Vector3(2.1f, 0.60f, 4.35f), new Vector3(0.3f, 0.18f, 0.3f), bloodMat, evLayer, "24_04", "Bloody Tissues");
        MakePhotoClue("Clue_24_12_2006Photos", clues, new Vector3(3.4f, 0.88f, 2.8f), new Vector3(0.55f, 0.06f, 0.45f), clueMat, evLayer, "24_12", "2006 Photograph Set");
        MakePhotoClue("Clue_24_13_2016Photos", clues, new Vector3(4.3f, 0.88f, 2.8f), new Vector3(0.55f, 0.06f, 0.45f), clueMat, evLayer, "24_13", "2016 Renovation Photo Set");

        // Entryway — Proxy Lease & Half-Burnt Painting
        MakeDocClue("Doc_24_06_ProxyLease", clues, new Vector3(-5.3f, 0.88f, -2.5f), new Vector3(0.42f, 0.05f, 0.55f), docMat, "24_06",
            "Proxy Lease Agreement",
            "RESIDENTIAL LEASE AGREEMENT — UNIT 4B\nSigned via third-party proxy agency.\nTenant legal name withheld on request. Landlord has never met the occupant.");
        MakePhotoClue("Clue_24_15_HalfBurntPainting", clues, new Vector3(-2.18f, 1.25f, -3.1f), new Vector3(0.12f, 0.85f, 1.05f), clueMat, evLayer, "24_15", "Half-Burnt Painting");

        // Living Room — Squeaking Floorboard -> Rusty Knife (24_11)
        GameObject knife24 = MakePhotoClue("Clue_24_11_RustyKnife", clues, new Vector3(-2.4f, 0.06f, 1.0f), new Vector3(0.45f, 0.08f, 0.16f), clueMat, evLayer, "24_11", "Rusty Knife");
        GameObject board = MakeBox("Puzzle_24_SqueakyFloorboard", clues, new Vector3(-2.4f, 0.05f, 1.0f), new Vector3(1.1f, 0.1f, 0.42f), woodMat, 0);
        AddLabel(board, "Squeaky Floorboard [E]", 0.16f);
        RevealableObject revBoard = board.AddComponent<RevealableObject>();
        revBoard.interactPrompt = "Lift Squeaking Floorboard";
        revBoard.openedStateFlag = "floorboard_2024_opened";
        revBoard.hideOnOpen = new[] { board };
        revBoard.showOnOpen = new[] { knife24 };

        // Bedroom — Garment Rack (24_05), Writer's Memoir (24_14), Safe Hint Note, Safe (1984) -> 24_07 & 24_08, Computer -> 24_09 & 24_10
        MakePhotoClue("Clue_24_05_GarmentRack", clues, new Vector3(5.0f, 1.0f, -3.8f), new Vector3(1.1f, 1.9f, 0.55f), clueMat, evLayer, "24_05", "Garment Rack of Work Clothes");
        MakeDocClue("Doc_24_14_WritersMemoir", clues, new Vector3(2.3f, 1.15f, -4.3f), new Vector3(0.35f, 0.45f, 0.16f), docMat, "24_14",
            "Writer's Published Memoir",
            "EXCERPT — CHAPTER 7:\n\"I rented the rumored 'haunted' apartment during its 2016 remodel. One night, half out of my mind, I stepped inside the antique wooden wardrobe—and swore I walked straight into another year.\"");

        MakeDocClue("Note_24_SafeComboHint", clues, new Vector3(2.9f, 0.88f, -0.35f), new Vector3(0.32f, 0.04f, 0.32f), docMat, "",
            "PI's Desk Scratchpad",
            "Changed the safe combination to the building's construction year so I don't forget: 1984.");

        GameObject safeContents = MakePhotoClue("Clue_24_07_SafeContents", clues, new Vector3(5.3f, 0.45f, -1.7f), new Vector3(0.55f, 0.45f, 0.55f), clueMat, evLayer, "24_07", "Safe Contents (Gun, Fake IDs, Cash)");
        GameObject passPostIt = MakeDocClue("Doc_24_08_PasswordPostIt", clues, new Vector3(5.3f, 0.92f, -1.7f), new Vector3(0.3f, 0.08f, 0.3f), docMat, "24_08",
            "Computer Password Post-it",
            "PC Login: PI_ADMIN\nPassword: 9482\n(Desk computer is now unlocked!)");

        GameObject safeObj = MakeBox("Puzzle_24_Safe", clues, new Vector3(5.3f, 0.5f, -1.7f), new Vector3(0.95f, 0.95f, 0.95f), metalMat, 0);
        AddLabel(safeObj, "PI's Safe [E]", 0.65f);
        KeypadLock safeLock = safeObj.AddComponent<KeypadLock>();
        safeLock.lockTitle = "PI's Safe";
        safeLock.correctCode = "1984";
        safeLock.unlockFlagToSet = "safe_2024_opened";
        safeLock.hideOnUnlock = new[] { safeObj };
        safeLock.showOnUnlock = new[] { safeContents, passPostIt };

        MakeDocClue("PC_24_09_PIContract", clues, new Vector3(3.55f, 1.25f, -0.35f), new Vector3(0.55f, 0.48f, 0.14f), metalMat, "24_09",
            "PC File: PI Retainer Contract",
            "CONFIDENTIAL CONTRACT\nClient retains Private Investigator to locate missing early canvases painted by the posthumously famous pseudonymous artist.",
            "Computer is password-protected! Find the login inside the safe.");

        MakeDocClue("PC_24_10_MissingPaintingsArticle", clues, new Vector3(4.25f, 1.25f, -0.35f), new Vector3(0.55f, 0.48f, 0.14f), metalMat, "24_10",
            "PC File: Famous Artist Missing Paintings Article",
            "ART WORLD MYSTERY\nWhere are the celebrated pseudonymous artist's missing early works? Curators believe the canvases disappeared from a local apartment around 2004.",
            "Computer is password-protected! Find the login inside the safe.");
    }

    // ==================== ERA 2006 (8 CLUES) ====================
    static void Populate2006(Transform lights, Transform furn, Transform clues, int evLayer)
    {
        AddEraLighting(lights, new Color(1.0f, 0.78f, 0.50f), 2.3f); // Sickly warm tungsten 2006

        Material woodMat = GetOrCreateMat("Mat_WoodWarm", new Color(0.42f, 0.28f, 0.17f));
        Material metalMat = GetOrCreateMat("Mat_Metal", new Color(0.32f, 0.35f, 0.38f));
        Material clueMat = GetOrCreateMat("Mat_Clue2006", new Color(0.90f, 0.55f, 0.20f));
        Material bloodMat = GetOrCreateMat("Mat_Blood", new Color(0.65f, 0.08f, 0.08f));
        Material docMat = GetOrCreateMat("Mat_Document", new Color(0.95f, 0.92f, 0.80f));
        Material tileMat = GetOrCreateMat("Mat_LooseTile", new Color(0.66f, 0.70f, 0.72f));

        // 2006 Furniture Layout (Security Guard's flat)
        MakeProp("Living_GuardTable", furn, new Vector3(-2.3f, 0.42f, 1.6f), new Vector3(1.6f, 0.84f, 0.9f), woodMat);
        MakeProp("Kitchen_Table", furn, new Vector3(3.8f, 0.42f, 2.7f), new Vector3(1.4f, 0.84f, 0.9f), woodMat);
        MakeProp("Kitchen_TrashBin", furn, new Vector3(2.1f, 0.28f, 4.35f), new Vector3(0.45f, 0.56f, 0.45f), metalMat);
        MakeProp("Bedroom_GuardBed", furn, new Vector3(4.3f, 0.32f, -3.5f), new Vector3(1.9f, 0.64f, 2.2f), woodMat);

        // Kitchen — Bloody Knife (06_01), Broken Woodcarving Knife (06_02), Gas Leak Bill (06_06)
        MakePhotoClue("Clue_06_01_BloodyKnife", clues, new Vector3(4.7f, 0.95f, 4.35f), new Vector3(0.45f, 0.1f, 0.18f), bloodMat, evLayer, "06_01", "Bloody Knife");
        MakePhotoClue("Clue_06_02_BrokenCarvingKnife", clues, new Vector3(2.1f, 0.60f, 4.35f), new Vector3(0.32f, 0.14f, 0.18f), clueMat, evLayer, "06_02", "Broken Woodcarving Knife");
        MakeDocClue("Doc_06_06_GasLeakBill", clues, new Vector3(3.8f, 0.88f, 2.7f), new Vector3(0.45f, 0.05f, 0.55f), docMat, "06_06",
            "Gas Leak Detection Bill & Memo",
            "INSPECTION REPORT (2006)\nTenant requested urgent carbon monoxide / gas check due to suspected hallucinations.\nResult: Only a negligible minor leak—not enough to cause visions.");

        // Living Room — Wood Chippings (06_03), Guard's Memo (06_05), Family Letter + 2004 Photos (06_07)
        MakePhotoClue("Clue_06_03_WoodChippings", clues, new Vector3(-1.5f, 0.04f, 3.85f), new Vector3(0.55f, 0.06f, 0.45f), clueMat, evLayer, "06_03", "Wood Chippings");
        MakeDocClue("Doc_06_05_GuardMemo", clues, new Vector3(-2.7f, 0.88f, 1.6f), new Vector3(0.42f, 0.05f, 0.52f), docMat, "06_05",
            "Security Guard's Memo",
            "NIGHT LOG:\nWoke up to a panicked intruder carving into the grandfather clock! Chased them out, set their bloody knife on the kitchen counter before my shift. Since then, they've vanished out of thin air twice. This flat is haunted.");
        MakeDocClue("Doc_06_07_FamilyLetter2004Photos", clues, new Vector3(-1.9f, 0.88f, 1.6f), new Vector3(0.45f, 0.05f, 0.52f), docMat, "06_07",
            "Security Guard's Family Letter & 2004 Photos",
            "Dear son, we found a great apartment for you! Enclosed are the old 2004 rental listing photos from before the previous art student vanished—look at all those unusual paintings hanging on the studio walls.");

        // Living Room — Locked Gun Cabinet (06_04) unlocked by Bathroom Tile Key (06_08)
        GameObject guardGun = MakePhotoClue("Clue_06_04_GuardGun", clues, new Vector3(-5.1f, 1.0f, 0.3f), new Vector3(0.45f, 0.25f, 0.55f), clueMat, evLayer, "06_04", "Locked Cabinet & Gun");
        GameObject gunCabinet = MakeBox("Puzzle_06_GunCabinet", clues, new Vector3(-5.1f, 0.95f, 0.3f), new Vector3(0.85f, 1.9f, 0.95f), woodMat, 0);
        AddLabel(gunCabinet, "Locked Gun Cabinet [E]", 1.1f);
        RevealableObject revCab = gunCabinet.AddComponent<RevealableObject>();
        revCab.interactPrompt = "Unlock Gun Cabinet";
        revCab.requiredFlag = "cabinet_2006_unlocked";
        revCab.hideUntilFlagMet = false;
        revCab.lockedMessage = "Locked tight. The guard must have hidden the key somewhere in the apartment.";
        revCab.openedStateFlag = "cabinet_2006_opened";
        revCab.hideOnOpen = new[] { gunCabinet };
        revCab.showOnOpen = new[] { guardGun };

        // Bathroom — Hidden Cabinet Key under Tile (06_08, only interactable after 16_02 in 2016)
        GameObject tile = MakeBox("Puzzle_06_BathroomTile", clues, new Vector3(-0.4f, 0.04f, -4.0f), new Vector3(0.55f, 0.07f, 0.55f), tileMat, 0);
        RevealableObject revTile = tile.AddComponent<RevealableObject>();
        revTile.interactPrompt = "Pry Up Loose Bathroom Tile (Take Key)";
        revTile.requiredFlag = "knows_bathroom_tile_location";
        revTile.hideUntilFlagMet = true;
        revTile.openedStateFlag = "tile_2006_opened";
        revTile.flagToSetOnOpen = "cabinet_2006_unlocked";
        revTile.collectEvidenceIdOnOpen = "06_08";
        revTile.openNotification = "Retrieved Hidden Cabinet Key from under the bathroom tile!";
        revTile.hideOnOpen = new[] { tile };
    }

    // ==================== ERA 2016 (4 CLUES) ====================
    static void Populate2016(Transform lights, Transform furn, Transform clues, int evLayer)
    {
        AddEraLighting(lights, new Color(0.95f, 0.97f, 0.98f), 2.7f); // Bright dusty remodel daylight

        Material tarpMat = GetOrCreateMat("Mat_DropCloth", new Color(0.75f, 0.78f, 0.80f));
        Material boxMat = GetOrCreateMat("Mat_Cardboard", new Color(0.65f, 0.52f, 0.36f));
        Material clueMat = GetOrCreateMat("Mat_Clue2016", new Color(0.30f, 0.78f, 0.55f));
        Material docMat = GetOrCreateMat("Mat_Document", new Color(0.95f, 0.92f, 0.80f));

        // 2016 Renovation Clutter & Writer's Moving Boxes
        MakeProp("Renov_PaintBuckets", furn, new Vector3(3.2f, 0.3f, 2.5f), new Vector3(0.8f, 0.6f, 0.8f), tarpMat);
        MakeProp("Renov_MovingBoxes", furn, new Vector3(3.8f, 0.55f, -2.5f), new Vector3(1.4f, 1.1f, 1.2f), boxMat);
        MakeProp("Renov_DropCloth", furn, new Vector3(-2.4f, 0.015f, 1.0f), new Vector3(2.0f, 0.03f, 1.4f), tarpMat);

        // Living Room — Knife Under Unfinished Floorboards (16_01, exact same spot as 24_11!)
        MakePhotoClue("Clue_16_01_SubfloorKnife", clues, new Vector3(-2.4f, 0.08f, 1.0f), new Vector3(0.45f, 0.08f, 0.18f), clueMat, evLayer, "16_01", "Knife Under Unfinished Floorboards");

        // Bathroom — Exposed Bathroom Tile Key & Worker Note (16_02, exact same spot as 06_08!)
        MakeDocClue("Doc_16_02_ExposedTileNote", clues, new Vector3(-0.4f, 0.08f, -4.0f), new Vector3(0.55f, 0.08f, 0.55f), docMat, "16_02",
            "Worker's Note: Exposed Bathroom Tile",
            "RENOVATION NOTE:\nLifted this loose corner bathroom tile and found an old brass cabinet key taped underneath! Previous tenant must have hidden it here years ago.");

        // Living Room — Electrician's Reminder Note (16_03) & Writer's Drafts (16_04)
        MakeDocClue("Doc_16_03_ElectricianNote", clues, new Vector3(-2.6f, 1.35f, 4.82f), new Vector3(0.45f, 0.45f, 0.08f), docMat, "16_03",
            "Electrician's Reminder Note",
            "WORK ORDER #14:\nStrip out the weird darkroom red-light studio wiring left over from the 2004 tenant before repainting.");

        MakePhotoClue("Clue_16_04_WritersClutter", clues, new Vector3(-0.5f, 0.45f, 0.6f), new Vector3(0.9f, 0.7f, 0.7f), clueMat, evLayer, "16_04", "Writer's Drafts & Renovation Clutter");
    }

    // ==================== ERA 2004 (8 CLUES) ====================
    static void Populate2004(Transform lights, Transform furn, Transform clues, int evLayer)
    {
        Light roomLight = AddEraLighting(lights, new Color(0.90f, 0.84f, 0.76f), 2.1f);

        // Red darkroom light controlled by RedLightStudioSwitch
        GameObject redLightObj = new GameObject("RedStudioLight");
        redLightObj.transform.SetParent(lights, false);
        redLightObj.transform.position = new Vector3(-2.0f, 2.55f, 2.5f);
        Light redLight = redLightObj.AddComponent<Light>();
        redLight.type = LightType.Point;
        redLight.color = new Color(1.0f, 0.08f, 0.08f);
        redLight.range = 16f;
        redLight.intensity = 6.5f;
        redLight.enabled = false;

        Material woodMat = GetOrCreateMat("Mat_WoodArt", new Color(0.36f, 0.25f, 0.16f));
        Material clueMat = GetOrCreateMat("Mat_Clue2004", new Color(0.72f, 0.35f, 0.85f));
        Material redMat = GetOrCreateMat("Mat_RedPigment", new Color(0.95f, 0.15f, 0.15f));
        Material docMat = GetOrCreateMat("Mat_Document", new Color(0.95f, 0.92f, 0.80f));

        // 2004 Studio Furniture Layout
        MakeProp("Studio_Desk", furn, new Vector3(-0.4f, 0.42f, 0.2f), new Vector3(1.5f, 0.84f, 0.85f), woodMat);
        MakeProp("Bedroom_StudentBed", furn, new Vector3(4.3f, 0.3f, -3.6f), new Vector3(1.8f, 0.6f, 2.1f), woodMat);
        MakeProp("Bedroom_Nightstand", furn, new Vector3(2.8f, 0.35f, -3.6f), new Vector3(0.65f, 0.7f, 0.65f), woodMat);

        // Kitchen — Student's Knife (04_01, same counter as 06_01!)
        MakePhotoClue("Clue_04_01_StudentsKnife", clues, new Vector3(4.7f, 0.95f, 4.35f), new Vector3(0.45f, 0.1f, 0.18f), clueMat, evLayer, "04_01", "The Student's Knife");

        // Entryway — Piled-up Unpaid Bills (04_03)
        MakePhotoClue("Clue_04_03_UnpaidBills", clues, new Vector3(-4.6f, 0.18f, -3.6f), new Vector3(0.65f, 0.32f, 0.55f), clueMat, evLayer, "04_03", "Piled-up Unpaid Bills");

        // Bedroom — Antidepressants (04_06)
        MakePhotoClue("Clue_04_06_Antidepressants", clues, new Vector3(2.8f, 0.82f, -3.6f), new Vector3(0.24f, 0.24f, 0.24f), clueMat, evLayer, "04_06", "Antidepressants");

        // Studio — Dated Paintings (04_05) & Workstation Canvas (04_07)
        MakePhotoClue("Clue_04_05_DatedPaintings", clues, new Vector3(-4.9f, 1.15f, 0.6f), new Vector3(0.2f, 1.4f, 1.5f), clueMat, evLayer, "04_05", "Dated Student Paintings (Happy to Sad)");
        MakePhotoClue("Clue_04_07_MinigameCanvas", clues, new Vector3(-0.2f, 1.25f, 3.2f), new Vector3(0.95f, 1.1f, 0.18f), clueMat, evLayer, "04_07", "Painting Minigame Canvas");

        // Studio — Hidden Coded Numbers (04_02, revealed ONLY under Red Light)
        GameObject codedNums = MakePhotoClue("Clue_04_02_CodedNumbers", clues, new Vector3(-2.7f, 1.55f, 4.82f), new Vector3(1.1f, 0.7f, 0.1f), redMat, evLayer, "04_02", "Red-Light Coded Numbers (0714)");

        // Studio — Red Light Lamp & Switch (04_08)
        GameObject redLamp = MakePhotoClue("Clue_04_08_RedLightLamp", clues, new Vector3(-1.05f, 1.25f, 3.2f), new Vector3(0.32f, 0.48f, 0.32f), redMat, evLayer, "04_08", "Red Light Lamp [E]");
        RedLightStudioSwitch redSwitch = redLamp.AddComponent<RedLightStudioSwitch>();
        redSwitch.redStudioLight = redLight;
        redSwitch.normalRoomLight = roomLight;
        redSwitch.redLightHiddenObjects = new[] { codedNums };

        // Studio Desk — Student's Locked Diary (04_04, Combo 0714 OR unlocked via DED_E5)
        GameObject diaryOpened = MakeDocClue("Doc_04_04_DiaryUnlocked", clues, new Vector3(-0.4f, 0.90f, 0.2f), new Vector3(0.55f, 0.08f, 0.42f), docMat, "04_04",
            "Student's Diary (Unlocked)",
            "DIARY FINAL ENTRY (2004):\nI sign my canvases under my pseudonym so nobody—not even my siblings—will track me down. The bills won't stop. Tonight I hid my code under the red light, locked this diary, and stepped inside the old antique wardrobe...");

        GameObject diaryLocked = MakePhotoClue("Puzzle_04_04_LockedDiary", clues, new Vector3(-0.4f, 0.92f, 0.2f), new Vector3(0.42f, 0.14f, 0.48f), clueMat, evLayer, "04_04", "Student's Locked Diary [E]");
        KeypadLock diaryLock = diaryLocked.AddComponent<KeypadLock>();
        diaryLock.lockTitle = "Student's Diary";
        diaryLock.correctCode = "0714";
        diaryLock.unlockFlagToSet = "diary_2004_unlocked";
        diaryLock.externalUnlockFlag = "diary_2004_unlocked";
        diaryLock.hideOnUnlock = new[] { diaryLocked };
        diaryLock.showOnUnlock = new[] { diaryOpened };
    }

    // ==================== HELPERS ====================
    static Light AddEraLighting(Transform parent, Color color, float intensity)
    {
        GameObject fillObj = new GameObject("Era_MainLight");
        fillObj.transform.SetParent(parent, false);
        fillObj.transform.position = new Vector3(-0.5f, 2.7f, 0.5f);
        Light main = fillObj.AddComponent<Light>();
        main.type = LightType.Point;
        main.color = color;
        main.range = 20f;
        main.intensity = intensity;

        GameObject dirObj = new GameObject("Era_SunRim");
        dirObj.transform.SetParent(parent, false);
        dirObj.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        Light dir = dirObj.AddComponent<Light>();
        dir.type = LightType.Directional;
        dir.color = color;
        dir.intensity = 0.55f;

        return main;
    }

    static GameObject MakePhotoClue(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int evLayer, string id, string display)
    {
        GameObject obj = MakeBox(name, parent, pos, scale, mat, evLayer);
        EvidenceTarget target = obj.AddComponent<EvidenceTarget>();
        target.evidenceId = id;
        target.displayName = display;
        AddLabel(obj, $"{id}\n{display}", scale.y * 0.5f + 0.16f);
        return obj;
    }

    static GameObject MakeDocClue(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, string id, string title, string body, string lockedMsg = "Locked.")
    {
        GameObject obj = MakeBox(name, parent, pos, scale, mat, 0);
        InteractableDocument doc = obj.AddComponent<InteractableDocument>();
        doc.evidenceId = id;
        doc.documentTitle = title;
        doc.fullText = body;
        doc.lockedMessage = lockedMsg;
        AddLabel(obj, string.IsNullOrEmpty(id) ? $"[E] {title}" : $"[E] {id}\n{title}", scale.y * 0.5f + 0.16f);
        return obj;
    }

    static GameObject MakeProp(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        return MakeBox(name, parent, pos, scale, mat, 0);
    }

    static GameObject MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = pos;
        box.transform.localScale = scale;
        box.layer = layer;

        Renderer rend = box.GetComponent<Renderer>();
        if (rend != null && mat != null)
            rend.sharedMaterial = mat;

        return box;
    }

    static void AddLabel(GameObject parent, string text, float yOffset)
    {
        GameObject labelObj = new GameObject("GreyboxLabel");
        labelObj.transform.SetParent(parent.transform, false);
        labelObj.transform.position = parent.transform.position + new Vector3(0f, yOffset, 0f);
        labelObj.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);

        TextMesh tm = labelObj.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 36;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
    }

    static GameObject CreateFolder(string name)
    {
        GameObject obj = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(obj, $"Create {name}");
        return obj;
    }

    static Material GetOrCreateMat(string matName, Color color)
    {
        if (!Directory.Exists(MatFolder))
            Directory.CreateDirectory(MatFolder);

        string assetPath = $"{MatFolder}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        mat = new Material(shader);
        mat.color = color;
        AssetDatabase.CreateAsset(mat, assetPath);
        return mat;
    }
}