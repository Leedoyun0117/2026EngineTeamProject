using UnityEngine;

namespace JJB.Script.MovingBlock
{
    [RequireComponent(typeof(MovingBlockMotor))]
    public class MovingBlock : MonoBehaviour, IPushSource
    {
        private MovingBlockMotor _motor;
        private PushableBlock _pushBlock;

        private void Awake()
        {
            _motor = GetComponent<MovingBlockMotor>();
        }

        private void OnEnable()
        {
            _motor.OnObstacleDetected += HandleObstacle;
            _motor.StartMoving();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Reverse")) 
                Reverse();
        }

        private void HandleObstacle(Collider2D obstacle)
        {
            var block = obstacle != null
                ? obstacle.GetComponentInParent<PushableBlock>()
                : null;

            if (block == null || !block.CompareTag("PushBlock"))
            {
                ReleaseCurBlock();
                return;
            }

            if (_pushBlock != block)
            {
                ReleaseCurBlock();
                _pushBlock = block;
            }

            block.ReceivePush(this, _motor.Dir, _motor.MoveSpeed);
        }

        public void OnPushBlocked()
        {
            Reverse();
        }

        private void Reverse()
        {
            ReleaseCurBlock();
            _motor.ReverseDirection();
        }

        private void ReleaseCurBlock()
        {
            if (!_pushBlock)
                return;

            _pushBlock.ReleasePush(this);
            _pushBlock = null;
        }

        private void OnDisable()
        {
            _motor.OnObstacleDetected -= HandleObstacle;

            ReleaseCurBlock();
            _motor.StopMoving();
        }
    }
}