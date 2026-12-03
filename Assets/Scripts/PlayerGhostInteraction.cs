using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerGhostInteraction : MonoBehaviour
{
    public GameObject lives;
    public GameObject ghosts;
    public Text score;

    GameObject[] sprites = new GameObject[3];

    int currentLife = 1;
    bool dying = false;

    // Start is called before the first frame update
    void Start()
    {
        sprites[0] = lives.transform.GetChild(0).gameObject;
        sprites[1] = lives.transform.GetChild(1).gameObject;
        sprites[2] = lives.transform.GetChild(2).gameObject;
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Hitbox" && !dying)
        {
            if (collision.gameObject.transform.parent.GetComponent<GhostMovement>().mode == Mode.SCATTER ||
                collision.gameObject.transform.parent.GetComponent<GhostMovement>().mode == Mode.RETREAT)
            {
                string[] texts = score.text.Split("\n");
                texts[1] = (int.Parse(texts[1]) + 500).ToString("D6");
                score.text = texts[0] + "\n" + texts[1];
                EatGhost(collision.gameObject.transform.parent.gameObject);
            }
            else
            {
                LoseLife();
            }
            
        }
    }

    public void LoseLife()
    {
        // Several ghost hitboxes can touch the player in the same frame; only lose one life.
        if (dying) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        dying = true;

        if (currentLife <= sprites.Length)
        {
            sprites[sprites.Length - currentLife].SetActive(false);
        }
        currentLife++;
        bool gameOver = currentLife > sprites.Length;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnLifeLost(gameOver);
        }
        else
        {
            ResetPosition();
            ghosts.GetComponent<ResetGhosts>().ResetLocation();
            dying = false;
        }
    }

    // Called by the GameManager when play resumes after the countdown.
    public void Revive()
    {
        dying = false;
    }

    public void EatGhost(GameObject ghost)
    {
        GhostMovement script = ghost.GetComponent<GhostMovement>();
        SpriteRenderer sprite = ghost.transform.GetChild(0).GetComponent<SpriteRenderer>();
        script.mode = Mode.RETREAT;
        sprite.color = new Color(0, 0, 0, 0);
    }

    public void ResetPosition()
    {
        Vector2 start = new Vector2(-0.2f, -2.2f);
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = start;
        }
        transform.position = start;
    }
}
