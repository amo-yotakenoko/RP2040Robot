
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

public class HeadCalibration : MonoBehaviour
{
    const float positionProbe = 0.001f;
    const float positionStep = 0.01f;
    const float rotationProbe = 0.05f;
    const float rotationStep = 3f;
    const int maxIterations = 10;

    UnityEngine.XR.InputDevice rightHandDevice;
    HeadServo headServo;
    MethodInfo headServoUpdate;

    // Start is called once before the first execution of Update after the MonoBehaviour is created

    void Start()
    {
        // StartCoroutine(Caliblation());

    }

    // Update is called once per frame
    void Update()
    {


        if (!rightHandDevice.isValid)
            rightHandDevice = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (!rightHandDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool pressed) || !pressed)
            return;

        if (headServo == null) headServo = FindFirstObjectByType<HeadServo>();
        if (headServo == null || headServo.angles == null || headServo.bestDiffs == null) return;

        if (headServoUpdate == null)
        {
            headServoUpdate = typeof(HeadServo).GetMethod(
                "Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
        if (headServoUpdate == null) return;
        print("StepTowardTarget" + CalcDiff());

        StepTowardTarget();
    }

    // Aボタンを押している間、小さく探って大きく動かし diff を減らす
    void StepTowardTarget()
    {
        for (int i = 0; i < maxIterations; i++)
        {

            Vector3 pos = transform.localPosition;
            Vector3 euler = transform.localEulerAngles;
            euler.z = 0f;

            float current = CalcDiff();

            for (int j = 0; j < 4; j++)
            {
                float maxMove = j < 3 ? positionStep : rotationStep;
                float probe = j < 3 ? positionProbe : rotationProbe;

                float plus = Evaluate(pos, euler, j, probe);
                float minus = Evaluate(pos, euler, j, -probe);

                float dir = 0f;
                if (plus < current && plus <= minus) dir = 1f;
                else if (minus < current) dir = -1f;
                if (dir == 0f) continue;

                // 改善する範囲でできるだけ大きく動く
                float m = maxMove;
                while (true)
                {
                    float use = Mathf.Max(m, probe);
                    AddStep(ref pos, ref euler, j, dir * use);
                    float value = Evaluate(pos, euler, j, 0f);
                    if (value < current)
                    {
                        current = value;
                        break;
                    }
                    AddStep(ref pos, ref euler, j, -dir * use);
                    if (use <= probe) break;
                    m = use * 0.5f;
                }
            }

            Apply(pos, euler);
            headServoUpdate.Invoke(headServo, null);
        }
    }

    float Evaluate(Vector3 pos, Vector3 euler, int i, float step)
    {
        AddStep(ref pos, ref euler, i, step);
        Apply(pos, euler);
        headServoUpdate.Invoke(headServo, null);
        return CalcDiff();
    }

    void AddStep(ref Vector3 pos, ref Vector3 euler, int i, float step)
    {
        if (i < 3)
            pos[i] += step;
        else
            euler.y += step;
    }

    void Apply(Vector3 pos, Vector3 euler)
    {
        transform.localPosition = pos;
        transform.localEulerAngles = new Vector3(euler.x, euler.y, 0f);
    }

    float CalcDiff()
    {
        float diffSum = 0f;
        for (int i = 0; i < headServo.angles.Length; i++)
        {
            float angle = headServo.angles[i];
            if (angle <= 0f || angle >= 180f)
            {
                diffSum += headServo.bestDiffs[i] * 1000f;
                print(headServo.bestDiffs[i]);
            }
            else
            {
                diffSum += Mathf.Abs(90f - angle);
            }
        }
        return diffSum;
    }




    void Caliblation()
    {


        Transform head = GameObject.Find("Head").transform;
        Transform target = GameObject.Find("HeadCalibrationTarget").transform;

        // this から見た head の相対姿勢(間に何段あっても同じ)
        Quaternion relRot = Quaternion.Inverse(this.transform.rotation) * head.rotation;
        Vector3 relPos = this.transform.InverseTransformPoint(head.position);

        // 1. 回転: head のワールド回転が target になるように this を回す
        this.transform.rotation = target.rotation * Quaternion.Inverse(relRot);

        // 2. 位置: head のワールド位置が target になるように this を動かす
        this.transform.position = target.position - this.transform.rotation * Vector3.Scale(relPos, this.transform.localScale);



    }
}
