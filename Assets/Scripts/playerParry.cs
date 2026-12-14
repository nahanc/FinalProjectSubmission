using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class playerParry : MonoBehaviour
{
    public float parryDuration = 0.25f;
    public float parryCooldown = 0.6f;
    public bool isParrying;
    public SpriteRenderer spriteRenderer;
    public Color normalColor = Color.blue;
    public Color parryColor = Color.yellow;
    private bool canParry = true;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && canParry)
        {
            StartCoroutine(Parry());
        }
    }

    IEnumerator Parry()
    {
        canParry = false;
        isParrying = true;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = parryColor;
        }

        Debug.Log("PARRY!");

        yield return new WaitForSeconds(parryDuration);

        isParrying = false;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = normalColor;
        }

        yield return new WaitForSeconds(parryCooldown);

        canParry = true;
    }

    public bool TryParry()
    {
        if (isParrying)
        {
            Debug.Log("SUCCESSFUL PARRY!");
            return true;
        }

        return false;
    }
}