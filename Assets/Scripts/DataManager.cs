using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DataManager : MonoBehaviour
{
    [SerializeField] private List<Item> items = new List<Item>();
    [SerializeField] private GameObject buttonContainer;
    [SerializeField] private ItemButtonManager itemButtonManager;

    private bool botonesCreados;

    void Start()
    {
        if (!botonesCreados)
            GameManager.instance.OnItemsMenu += CreateButton;
    }

    /// <summary>
    /// Crea los botones de modelos sin abrir el menú. Se usa en modo voz para que
    /// los comandos como "catarata" funcionen desde el inicio.
    /// </summary>
    public void EnsureButtonsCreated()
    {
        CreateButton();
    }

    public void CreateButton()
    {
        if (botonesCreados)
            return;

        botonesCreados = true;

        foreach (var item in items)
        {
            ItemButtonManager itemButton;
            itemButton = Instantiate(itemButtonManager, buttonContainer.transform);

            // Asignar las propiedades
            itemButton.ItemName = item.itemName;
            itemButton.ItemDescription = item.itemDescription;
            itemButton.ItemImage = item.itemImage;
            itemButton.Item3DModel = item.item3DModel;
            itemButton.ItemData = item;
            itemButton.name = item.itemName;

            itemButton.Initialize();
        }

        GameManager.instance.OnItemsMenu -= CreateButton;
    }
}