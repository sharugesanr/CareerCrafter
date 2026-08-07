import { useNavigate } from 'react-router-dom'
import { useAuth } from '../../context/AuthContext'

/**
 * The ENTIRE Organization Admin experience until a Platform Admin approves the organization.
 * Per the Enterprise Architecture Refactor spec: no Employer creation, no job posting, no
 * employee management, no analytics, no Internal Mobility — just this message. Once Phase 3/4
 * add the real Organization Admin Dashboard, an Approved organization should route there instead
 * (this page stays as the landing spot for Pending/Rejected/Suspended organizations).
 */
export default function OrganizationPendingVerification() {
  const navigate = useNavigate()
  const { user, organizationVerificationStatus, logout } = useAuth()

  const handleLogout = () => {
    logout()
    navigate('/login')
  }

  const statusCopy = {
    Pending: {
      heading: 'Your organization is waiting for verification.',
      body: 'A Platform Admin needs to review and approve your organization before you can create Employer accounts, post jobs, or manage your team. We\'ll notify you once a decision is made — no action is needed from you right now.',
      badgeClass: 'bg-warning text-dark'
    },
    Rejected: {
      heading: 'Your organization registration was not approved.',
      body: 'A Platform Admin reviewed your organization and did not approve it. Contact CareerCrafter support if you believe this was a mistake.',
      badgeClass: 'bg-danger'
    },
    Suspended: {
      heading: 'Your organization has been suspended.',
      body: 'A Platform Admin has suspended this organization. Contact CareerCrafter support for details.',
      badgeClass: 'bg-secondary'
    }
  }

  const status = organizationVerificationStatus || 'Pending'
  const copy = statusCopy[status] || statusCopy.Pending

  return (
    <div className="d-flex align-items-center justify-content-center" style={{ minHeight: '100vh', background: '#f4f6f9' }}>
      <div className="card shadow-sm p-4" style={{ maxWidth: 480 }}>
        <div className="text-center mb-3">
          <span className={`badge ${copy.badgeClass} mb-3`}>{status}</span>
          <h5 className="mb-2">{copy.heading}</h5>
          <p className="text-muted mb-0">{copy.body}</p>
        </div>
        <hr />
        <p className="text-center text-muted small mb-3">
          Signed in as {user?.fullName} ({user?.email})
        </p>
        <button className="btn btn-outline-secondary w-100" onClick={handleLogout}>
          Logout
        </button>
      </div>
    </div>
  )
}
