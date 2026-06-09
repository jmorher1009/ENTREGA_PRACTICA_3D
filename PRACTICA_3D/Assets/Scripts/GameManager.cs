using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("Agents")]
    public VolleyballAgent[] agents;

    [Header("Player")]
    public ThirdPersonController player;
    public Transform playerSpawnPoint;

    [Header("Enemy")]
    public EnemyBot enemyBot;

    [Header("Ball")]
    public Transform ball;
    public Rigidbody ballRb;
    public Ball ballScript;
    public Transform ballSpawn;

    [Header("Camera")]
    public CameraFollow cameraFollow;
    
    [Header("UI Score")]
    public TextMeshProUGUI teamAText;
    public TextMeshProUGUI teamBText;

    [Header("UI Point")]
    public TextMeshProUGUI textoPunto;
    
    [Header("UI Game Over")]
    public GameObject panelVictoria;
    public TextMeshProUGUI textoVictoria;
    public TextMeshProUGUI textoMarcadorFinal;
    public TMP_InputField inputNombre;

    [Header("Sonidos")]
    public AudioSource cheersSonido;
    public AudioSource abucheoSonido;
    public AudioSource puntoSonido;

    [Header("Match")]
    public int puntosParaGanar = 5;
    public bool esEntrenamiento = false;
    int scoreA = 0;
    int scoreB = 0;
    bool pointSequenceRunning = false;
    bool gameFinished = false;

    void Start()
    {
        UpdateUI();
        if (panelVictoria != null)
        {
            panelVictoria.SetActive(false);
        }
        if (textoPunto != null)
        {
            textoPunto.gameObject.SetActive(false);
        }
        ResetRally();
    }

    public void TeamScored(int team)
    {
        if (pointSequenceRunning)
            return;
        if (gameFinished)
            return;
        pointSequenceRunning = true;

        if (team == 0)
        {
            scoreA++;
            if (cheersSonido != null)
            {
                cheersSonido.Play();
            } 
        }
        else
        {
            scoreB++;
            if (abucheoSonido != null)
            {
                abucheoSonido.Play();
            }
        }

        UpdateUI();
        foreach (var agent in agents)
        {
            if (agent == null)
                continue;

            if (!agent.receivesTrainingRewards)
                continue;

            if (agent.teamId == team)
            {
                agent.RewardPoint();
            }
            else
            {
                agent.PunishMiss();
            }
        }

        if (scoreA >= puntosParaGanar || scoreB >= puntosParaGanar)
        {        
            if (esEntrenamiento)
            {
                scoreA = 0;
                scoreB = 0;
                UpdateUI();
                foreach (var agent in agents)
                {
                    if (agent != null)
                    {
                        agent.EndEpisode();
                    }
                }
                ResetRally();
                pointSequenceRunning = false;
                return;
            }
            StartCoroutine(EndMatchSequence());
            return;
        }

        if (esEntrenamiento)
        {
            ResetRally();
            pointSequenceRunning = false;
            return;
        }
        StartCoroutine(PointSequence(team));
    }

    IEnumerator PointSequence(int team)
    {
        FreezeAll(true);

        if (cameraFollow != null)
        {
            cameraFollow.SetPointView(true);
        }

        if (textoPunto != null)
        {
            textoPunto.gameObject.SetActive(true);
            textoPunto.text = team == 0 ? "PUNTO PARA JUGADOR" : "PUNTO PARA AGENTE";
        }

        yield return new WaitForSeconds(3f);

        if (cameraFollow != null)
        {
            cameraFollow.SetPointView(false);
        }

        if (textoPunto != null)
        {
            textoPunto.gameObject.SetActive(false);
        }

        ResetRally();

        if (puntoSonido != null)
        {
            puntoSonido.Play();
        }

        FreezeAll(false);
        pointSequenceRunning = false;
    }
    
    IEnumerator EndMatchSequence()
    {
        gameFinished = true;
        FreezeAll(true);
 
        if (cameraFollow != null)
        {
            cameraFollow.SetPointView(true);
        }

        yield return new WaitForSeconds(2f);
 
        if (panelVictoria != null)
        {
            panelVictoria.SetActive(true);
        }

        if (textoVictoria != null)
        {
            textoVictoria.text = scoreA < scoreB ? "HAS PERDIDO" : "HAS GANADO";
        }

        if (textoMarcadorFinal != null)
        {
            textoMarcadorFinal.text = scoreA + " - " + scoreB;
        }
    }

    public void GuardarRanking()
    {
        if (GestorRankings.Instancia == null)
            return;

        string nombreJugador = "Jugador";
        
        if (inputNombre != null && !string.IsNullOrWhiteSpace(inputNombre.text))
        {
            nombreJugador = inputNombre.text;
        }

        GestorRankings.Instancia.GuardarEntrada(nombreJugador, scoreA, scoreB);
        SceneManager.LoadScene("MenuPrincipal");
    }
     
    public void ResetRally()
    { 
        if (player != null && playerSpawnPoint != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();

            if (cc != null)
            {
                cc.enabled = false;
            }

            player.transform.position = playerSpawnPoint.position;
            player.transform.rotation = playerSpawnPoint.rotation;
            player.ResetPlayerState();

            if (cc != null)
            {
                cc.enabled = true;
            }
        }

        foreach (var agent in agents)
        {
            if (agent == null)
                continue;
            agent.ResetAgent(agent.StartPosition);
            agent.ResetAgentState();
        }

        if (enemyBot != null)
        {
           enemyBot.SetFrozen(false);
        }
 
        if (ball != null && ballSpawn != null && ballRb != null)
        {
            ballRb.isKinematic = true;
            Vector3 spawnPosition = ballSpawn.position;
            spawnPosition.x += Random.Range(-3.5f, 3.5f);
            spawnPosition.y = ballSpawn.position.y;
            spawnPosition.z = ballSpawn.position.z;
            ball.position = spawnPosition;
            ball.rotation = Quaternion.identity;
            StartCoroutine(ResetBallPhysics());
        }

        if (ballScript != null)
        {
            ballScript.ResetBallState();
        }
    }

    IEnumerator ResetBallPhysics()
    {
        yield return new WaitForFixedUpdate();

        if (ballRb == null)
            yield break;

        ballRb.isKinematic = false;

        yield return new WaitForFixedUpdate();

        ballRb.linearVelocity = Vector3.zero;

        ballRb.angularVelocity = Vector3.zero;
    }
     
    void FreezeAll(bool freeze)
    {
        foreach (var agent in agents)
        {
            if (agent != null)
            {
                agent.SetFrozen(freeze);
            }
        }

        if (player != null)
        {
            player.SetFrozen(freeze);
        }

        if (enemyBot != null)
        {
            enemyBot.SetFrozen(freeze);
        }
    }

    void UpdateUI()
    {
        if (teamAText != null)
        {
            teamAText.text =
                scoreA.ToString();
        }

        if (teamBText != null)
        {
            teamBText.text =
                scoreB.ToString();
        }
    }
}

