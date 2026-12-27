using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SojaExiles

{
	public class opencloseDoor1 : MonoBehaviour
	{

		public Animator openandclose1;
		public bool open;
		public Transform Player;

		private Camera _cachedCam;

		void Start()
		{
			open = false;
		}

		void Update()
		{
			if (Player == null || !Input.GetMouseButtonDown(0)) return;
			if ((Player.position - transform.position).sqrMagnitude >= 225f) return;

			if (_cachedCam == null || !_cachedCam.isActiveAndEnabled) _cachedCam = Camera.main;
			if (_cachedCam == null) return;

			Ray ray = _cachedCam.ScreenPointToRay(Input.mousePosition);
			if (Physics.Raycast(ray, out RaycastHit hit, 15f) && (hit.transform == transform || hit.transform.IsChildOf(transform)))
			{
				if (!open)
				{
					openandclose1.Play("Opening 1");
					open = true;
				}
				else
				{
					openandclose1.Play("Closing 1");
					open = false;
				}
			}
		}


	}
}