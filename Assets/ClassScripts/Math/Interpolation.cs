public static class Interpolation
{
	public static MyQuaternion SLERP( MyQuaternion q_0 , MyQuaternion q_1, float t)
	{
		float dot = MyQuaternion.ScalarProduct(q_0, q_1);
		dot = MyMath.Clamp(dot, -1f, 1f);
		float Omega = MyMath.Acos(dot);

		float s_t = MyMath.Sin(t * Omega);
		float tau = 1 - t;
		float s_tau = MyMath.Sin(tau * Omega);
		float s_omega = MyMath.Sin(Omega);
		if (s_omega < 1e-5f) {
			MyQuaternion q_l = MyQuaternion.Sum(MyQuaternion.ProductByScalar(q_0, 1.0f - t), MyQuaternion.ProductByScalar(q_1, t));
			if (q_l.Norm() < 1e-6f) return q_0;
			return q_l.Normalize();
		}

		MyQuaternion q_t = MyQuaternion.Sum(MyQuaternion.ProductByScalar(q_0, s_tau /s_omega ),
			               MyQuaternion.ProductByScalar(q_1, s_t / s_omega));

		return q_t;

	}

	public static MyQuaternion SLERP(MyQuaternion q_0, float angle, MyVector3 axis, float time) { 
	 
		MyQuaternion finalQuaternion = new MyQuaternion(axis, angle);

		return SLERP(q_0, finalQuaternion, time);
	
	}
}
