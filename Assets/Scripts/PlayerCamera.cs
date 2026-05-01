using FishNet.Object;
using UnityEngine;

public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private Vector3 _offset = new(0f, 8f, -6f);
    [SerializeField] private bool _lookAtPlayer = true;

    private Camera _camera;

    public override void OnStartNetwork()
    {
        base.OnStartNetwork();

        // В OnStartNetwork в FishNet нельзя использовать base.IsOwner.
        // Поэтому используем Owner.IsLocalClient.
        if (!base.Owner.IsLocalClient)
        {
            enabled = false;
            return;
        }

        _camera = Camera.main;
    }

    private void LateUpdate()
    {
        if (_camera == null)
            return;

        _camera.transform.position = transform.position + _offset;

        if (_lookAtPlayer)
            _camera.transform.LookAt(transform.position + Vector3.up * 1.2f);
    }
}