using TMPro;
using UnityEngine;
using System.Collections;

public class VisualizadorRankingsUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoRankings;

    private void OnEnable()
    {
        StartCoroutine(ActualizarConRetraso());
    }

    private IEnumerator ActualizarConRetraso()
    {
        yield return null; // espera un frame

        ActualizarUI();
    }

    public void ActualizarUI()
    {
        if (GestorRankings.Instancia != null && textoRankings != null)
        {
            textoRankings.text = GestorRankings.Instancia.ObtenerTextoFormateado();
            Debug.Log("Ranking actualizado desde el Gestor.");
        }
        else
        {
            Debug.LogWarning($"Instancia: {GestorRankings.Instancia} | Texto: {textoRankings}");
        }
    }
}