using UnityEngine;

namespace AshenSanctum
{
    public class ExpGem : MonoBehaviour
    {
        public int ExpValue { get; private set; }
        public int Tier { get; private set; }
        public bool IsMagnetized { get; private set; }

        private const float BaseGroundY = 0f;
        private const float HopDuration = 0.28f;
        private const float CollectDistance = 0.75f;
        private const float MinMagnetSpeed = 12f;
        private const float MaxMagnetSpeed = 22f;
        private const float MagnetAcceleration = 28f;

        private Vector3 _hopStartPos;
        private Vector3 _hopEndPos;
        private float _hopElapsed;
        private bool _hopComplete;
        private float _magnetSpeed;
        private bool _collected;

        public void Initialize(int expValue, int tier)
        {
            ExpValue = Mathf.Max(1, expValue);
            Tier = Mathf.Clamp(tier, 0, 2);
            IsMagnetized = false;
            _collected = false;
            _magnetSpeed = MinMagnetSpeed;

            ProceduralMeshFactory.CreateExpGemVisual(Tier, transform);

            Vector3 origin = transform.position;
            origin.y = BaseGroundY;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float hopDist = Random.Range(0.35f, 0.85f);
            Vector3 target = origin + new Vector3(Mathf.Cos(angle) * hopDist, 0f, Mathf.Sin(angle) * hopDist);
            if (GothicArenaBuilder.Instance != null)
            {
                target = GothicArenaBuilder.Instance.ClampToArena(target, 0.35f);
            }
            target.y = BaseGroundY;

            _hopStartPos = origin;
            _hopEndPos = target;
            _hopElapsed = 0f;
            _hopComplete = false;
            transform.position = _hopStartPos;
        }

        public void AddMergedExp(int extraExp)
        {
            if (extraExp <= 0)
            {
                return;
            }

            ExpValue += extraExp;
            float newScale = Mathf.Min(1.45f, transform.localScale.x + 0.08f);
            transform.localScale = Vector3.one * newScale;
        }

        private void OnDestroy()
        {
            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.NotifyGemRemoved(this);
            }
        }

        private void Update()
        {
            if (_collected || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                return;
            }

            float dt = Time.deltaTime;

            PlayerController player = PlayerController.Instance;
            if (player == null || player.IsDead || player.Stats == null)
            {
                UpdateIdleMotion(dt);
                return;
            }

            Vector3 playerPos = player.transform.position;
            float dx = playerPos.x - transform.position.x;
            float dz = playerPos.z - transform.position.z;
            float sqrDist = dx * dx + dz * dz;

            if (!IsMagnetized)
            {
                float pickupRadius = player.Stats.PickupRadius;
                if (sqrDist <= pickupRadius * pickupRadius)
                {
                    IsMagnetized = true;
                    _hopComplete = true;
                    _magnetSpeed = MinMagnetSpeed;
                }
            }

            if (IsMagnetized)
            {
                transform.Rotate(0f, 180f * dt, 0f, Space.World);
                _magnetSpeed = Mathf.Min(MaxMagnetSpeed, _magnetSpeed + MagnetAcceleration * dt);
                Vector3 target = new Vector3(playerPos.x, 0.38f, playerPos.z);
                Vector3 toTarget = target - transform.position;
                float dist = toTarget.magnitude;

                if (dist <= CollectDistance || dist <= _magnetSpeed * dt)
                {
                    Collect(player);
                    return;
                }

                transform.position += (toTarget / dist) * (_magnetSpeed * dt);
            }
            else
            {
                UpdateIdleMotion(dt);
            }
        }

        private void UpdateIdleMotion(float dt)
        {
            if (!_hopComplete)
            {
                _hopElapsed += dt;
                float t = Mathf.Clamp01(_hopElapsed / HopDuration);
                Vector3 pos = Vector3.Lerp(_hopStartPos, _hopEndPos, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.65f;
                transform.position = pos;

                if (t >= 1f)
                {
                    _hopComplete = true;
                    transform.position = _hopEndPos;
                }
            }
        }

        private void Collect(PlayerController player)
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            GameEvents.RaisePlaySfx(SfxType.ExpPickup, 0.85f);

            if (WaveDirector.Instance != null)
            {
                WaveDirector.Instance.NotifyGemRemoved(this);
            }

            if (player != null && player.Stats != null)
            {
                player.Stats.AddExp(ExpValue);
            }

            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
