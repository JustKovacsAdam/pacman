using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerPickup : MonoBehaviour
{
    public GameObject ghosts;
    GhostMovement [] ghostScripts = new GhostMovement[4];
    SpriteRenderer[] ghostSprites = new SpriteRenderer[4];
    float counter = 0;
    bool scatterActive = false;

    const float ScatterDuration = 5f;
    // Ghosts start blinking this many seconds before they turn back to normal.
    const float BlinkTime = 2f;
    const float BlinkInterval = 0.2f;
    static readonly Color ScaredColor = new Color(0, 0, 1);
    static readonly Color BlinkColor = Color.white;

    // Start is called before the first frame update
    void Start()
    {
        for (int i = 0; i < ghosts.transform.childCount; i++)
        {
            ghostScripts[i] = ghosts.transform.GetChild(i).GetComponent<GhostMovement>();
            ghostSprites[i] = ghosts.transform.GetChild(i).transform.GetChild(0).GetComponent<SpriteRenderer>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (scatterActive)
        {
            if (counter > 0)
            {
                counter -= Time.deltaTime;
                if (counter > 0 && counter < BlinkTime)
                {
                    bool blinkOn = Mathf.FloorToInt(counter / BlinkInterval) % 2 == 0;
                    SetScaredGhostColor(blinkOn ? BlinkColor : ScaredColor);
                }
            }
            else
            {
                scatterActive = false;
                counter = 0;
                StopScatterMode();
            }
        }
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Pellet")
        {
            collision.gameObject.SetActive(false);
            if (collision.name == "Special")
            {
                StartScatterMode();
            }
            
        }
    }

    public void StartScatterMode()
    {
        for (int i = 0; i < ghostScripts.Length; i++)
        {
            ghostScripts[i].mode = Mode.SCATTER;
            ghostSprites[i].color = ScaredColor;
        }
        counter = ScatterDuration;
        scatterActive = true;
        
    }

    public void StopScatterMode()
    {
        for (int i = 0; i < ghostScripts.Length; i++)
        {
            if (ghostScripts[i].mode == Mode.SCATTER)
            {
                ghostScripts[i].mode = Mode.CHASE;
                ghostSprites[i].color = ghostScripts[i].PickColor();
            }   
        }
    }

    // Called after losing a life: cancel scared mode and give every ghost its normal color back.
    public void ResetScatter()
    {
        scatterActive = false;
        counter = 0;
        for (int i = 0; i < ghostScripts.Length; i++)
        {
            ghostSprites[i].color = ghostScripts[i].PickColor();
        }
    }

    void SetScaredGhostColor(Color color)
    {
        for (int i = 0; i < ghostScripts.Length; i++)
        {
            if (ghostScripts[i].mode == Mode.SCATTER)
            {
                ghostSprites[i].color = color;
            }
        }
    }
}
