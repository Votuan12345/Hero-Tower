using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO.Compression;

public class Test : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        using FileStream fileStream = new FileStream(path, FileMode.Create);
        using GZipStream gzip = new GZipStream(fileStream, CompressionMode.Compress);
        gzip.Write(jsonBytes, 0, jsonBytes.Length);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
