using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MenuPausa : MonoBehaviour
{
    [SerializeField] private GameObject BotonPausa;
    [SerializeField] private GameObject MPausa;

    public void Pausa()
    {
        Time.timeScale = 0f;
        BotonPausa.SetActive(false);
        MPausa.SetActive(true);
    }

    public void Reanudar()
    {
        Time.timeScale = 1f;
        BotonPausa.SetActive(true);
        MPausa.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (Time.timeScale == 0f)
            {
                Reanudar();
            }
            else
            {
                Pausa();
            }
        }
    }

    public void Salir()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex - 1);
    }
}