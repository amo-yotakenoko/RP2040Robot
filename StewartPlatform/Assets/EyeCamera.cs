using UnityEngine;
using System.Collections.Generic;

public class EyeCamera : MonoBehaviour
{
    Transform vrHead;
    public Vector3 initialOffset;
    public Quaternion initialRotationOffset;
    float hfovDeg = 36.5f;


    public float delay;

    class Trajectory
    {

        public Vector3 position;
        public Quaternion rotation;
        public float time;

        public Trajectory(GameObject obj)
        {
            position = obj.transform.position;
            rotation = obj.transform.rotation;
            time = Time.time;


        }

    }

    Queue<Trajectory> trajectory = new Queue<Trajectory>();
    void Awake()
    {
        vrHead = GameObject.Find("Main Camera").transform;

        // スケールを考慮せず、回転だけで相対位置を取得
        // initialOffset =
        //     Quaternion.Inverse(vrHead.rotation) *
        //     (transform.position - vrHead.position);

        initialRotationOffset =
            Quaternion.Inverse(vrHead.rotation) * transform.rotation;
        // initialOffset = new Vector3(0, 0, 5);
        // initialRotationOffset.x = 0;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        // 現在の状態を記録
        Trajectory t = new Trajectory(vrHead.gameObject);
        trajectory.Enqueue(t);

        // 0.1秒前の状態まで進める
        while (trajectory.Count > 1 &&
               trajectory.Peek().time < Time.time - delay)
        {
            Trajectory target = trajectory.Dequeue();

            transform.position =
           target.position + target.rotation * initialOffset;

            transform.rotation =
                target.rotation * initialRotationOffset;
        }

        float widthScale = 2f * initialOffset.z * Mathf.Tan(hfovDeg * 0.5f * Mathf.Deg2Rad);
        this.transform.localScale = new Vector3(widthScale, widthScale, widthScale) / 10f;


    }
}
