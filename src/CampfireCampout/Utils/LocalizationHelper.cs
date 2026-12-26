using UnityEngine;
using System.Collections.Generic;

namespace CampfireCampout.Utils;

internal class LocalizationHelper
{
    public static void InitTranslations(GameObject gameObject)
    {
        var item = gameObject.GetComponent<Item>();
        if (item != null)
        {
            InitTranslations(item);
        }
    }
    public static void InitTranslations(Item item)
    {
        LocalizedText.Language[] languages = (LocalizedText.Language[])System.Enum.GetValues(typeof(LocalizedText.Language));
        InitNameTranslations(languages, item);
        InitMainInteractTranslations(languages, item);
        InitSecondaryInteractTranslations(languages, item);
    }

    private static void InitNameTranslations(LocalizedText.Language[] languages, Item item)
    {
        string itemName = item.UIData.itemName;
        string nameIndex = LocalizedText.GetNameIndex(itemName.ToUpperInvariant());
        if (!LocalizedText.mainTable.ContainsKey(nameIndex))
        {
            List<string> list = new List<string>(languages.Length);
            for (int i = 0; i < languages.Length; i++)
            {
                list.Add(itemName);
            }

            LocalizedText.mainTable.Add(nameIndex, list);
        }
    }

    private static void InitMainInteractTranslations(LocalizedText.Language[] languages, Item item)
    {
        string mainInteractPrompt = item.UIData.mainInteractPrompt;
        string key = mainInteractPrompt.ToUpperInvariant();
        if (!LocalizedText.mainTable.ContainsKey(key))
        {
            List<string> list = new List<string>(languages.Length);
            for (int i = 0; i < languages.Length; i++)
            {
                list.Add(mainInteractPrompt);
            }

            LocalizedText.mainTable.Add(key, list);
        }
    }

    private static void InitSecondaryInteractTranslations(LocalizedText.Language[] languages, Item item)
    {
        string secondaryInteractPrompt = item.UIData.secondaryInteractPrompt;
        string key = secondaryInteractPrompt.ToUpperInvariant();
        if (!LocalizedText.mainTable.ContainsKey(key))
        {
            List<string> list = new List<string>(languages.Length);
            for (int i = 0; i < languages.Length; i++)
            {
                list.Add(secondaryInteractPrompt);
            }

            LocalizedText.mainTable.Add(key, list);
        }
    }
}