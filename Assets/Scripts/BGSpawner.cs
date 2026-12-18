using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BGSpawner : MonoBehaviour
{
    [SerializeField] Vector2[] spawnPos = new Vector2[2];

    public void InitBGFunc()
    {
        spawnPos = new Vector2[2] { new Vector2(-360.0f, 0f), new Vector2(-1800.0f, 0f) };
        SpawnBGFunc(spawnPos[0]);
        SpawnBGFunc(spawnPos[1]);
    }

    public void SpawnBGFunc(Vector2 startPos)
    {
        GameObject obj = MemoryPoolManager.instance.GetObject("BGParent");
        RectTransform rt = (RectTransform)obj.transform;
        rt.localScale = Vector3.one;
        obj.GetComponent<BGAnim>().InitFunc(startPos);
        obj.SetActive(true);
    }

}
