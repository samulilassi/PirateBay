using UnityEngine;

// JOB: if the player falls into the sea (no swimming yet), put them back where they started.
// Temporary helper until we build swimming.
public class PlayerRespawn : MonoBehaviour
{
    [SerializeField] WaterSettings water;

    Vector3 spawnPosition;
    Quaternion spawnRotation;
    CharacterController controller;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    void Update()
    {
        if (transform.position.y > water.seaLevel - water.respawnDepth)
            return;

        // A CharacterController must be switched off to teleport it.
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        controller.enabled = true;
    }
}
