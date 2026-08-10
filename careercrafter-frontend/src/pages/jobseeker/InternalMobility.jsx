import { useState, useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import api from '../../services/api'
import useAutoDismissMessage from '../../hooks/useAutoDismissMessage'

const REQUEST_STATUS_BADGE = { Pending: 'bg-warning text-dark', Approved: 'bg-success', Rejected: 'bg-danger', Removed: 'bg-secondary' }

/**
 * Phase 9 fix: this page used to only show the scored internal-only job list (Phase 7 / T54),
 * which only ever works once a candidate is already an approved internal employee somewhere —
 * getting to that Approved state at all previously required calling
 * InternalMobilityController's endpoints directly via Swagger, since no frontend page ever
 * exposed the "request to join an organization" flow (Enterprise Architecture Refactor, Phase 4)
 * to Job Seekers. This page now drives that whole flow: check your own request history first,
 * and only fall through to the internal-jobs list once you have an Approved membership.
 */
export default function InternalMobility() {
  const navigate = useNavigate()
  const [loading, setLoading] = useState(true)
  const [myRequests, setMyRequests] = useState([])
  const [jobs, setJobs] = useState(null) // null until we know whether the candidate is approved
  const [message, setMessage] = useState(null)
  useAutoDismissMessage(message, setMessage)

  // Request-a-join-organization form state
  const [organizations, setOrganizations] = useState([])
  const [employers, setEmployers] = useState([])
  const [form, setForm] = useState({ organizationId: '', employerProfileId: '', notes: '' })
  const [employersLoading, setEmployersLoading] = useState(false)
  const [submitting, setSubmitting] = useState(false)

  const hasApprovedOrPendingRequest = myRequests.some(r => r.status === 'Approved' || r.status === 'Pending')

  useEffect(() => {
    refreshAll()
  }, [])

  const refreshAll = async () => {
    setLoading(true)
    try {
      const requestsRes = await api.get('/internal-mobility/requests/mine')
      setMyRequests(requestsRes.data)
    } catch (err) {
      console.error(err)
    }

    try {
      const jobsRes = await api.get('/jobs/internal-mobility')
      setJobs(jobsRes.data)
    } catch (err) {
      setJobs(null) // not (yet) an approved internal employee anywhere — show the request flow instead
    }

    try {
      const orgsRes = await api.get('/internal-mobility/organizations')
      setOrganizations(orgsRes.data)
    } catch (err) {
      console.error(err)
    }

    setLoading(false)
  }

  const handleOrganizationChange = async (e) => {
    const organizationId = e.target.value
    setForm({ ...form, organizationId, employerProfileId: '' })
    setEmployers([])
    if (!organizationId) return

    setEmployersLoading(true)
    try {
      const res = await api.get(`/internal-mobility/organizations/${organizationId}/employers`)
      setEmployers(res.data)
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to load employers for this organization.' })
    } finally {
      setEmployersLoading(false)
    }
  }

  const handleSubmitRequest = async (e) => {
    e.preventDefault()
    if (!form.organizationId || !form.employerProfileId) {
      setMessage({ type: 'danger', text: 'Please select both an organization and an employer contact.' })
      return
    }

    setSubmitting(true)
    try {
      await api.post('/internal-mobility/requests', {
        organizationId: parseInt(form.organizationId),
        employerProfileId: parseInt(form.employerProfileId),
        notes: form.notes || null
      })
      setMessage({ type: 'success', text: 'Request submitted. Your organization admin will review it.' })
      setForm({ organizationId: '', employerProfileId: '', notes: '' })
      setEmployers([])
      await refreshAll()
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to submit request.' })
    } finally {
      setSubmitting(false)
    }
  }

  if (loading) return <div className="text-center py-5"><div className="spinner-border text-primary" /></div>

  return (
    <div>
      <h4 className="mb-1">Internal Mobility</h4>
      <p className="text-muted mb-4">Open roles at your own organization, scored against your skill profile.</p>

      {message && <div className={`alert alert-${message.type}`}>{message.text}</div>}

      {/* Your own request history, if any */}
      {myRequests.length > 0 && (
        <div className="card p-3 mb-4 shadow-sm">
          <h6 className="mb-3">Your Internal Employee Requests</h6>
          {myRequests.map(r => (
            <div key={r.employeeOrganizationId} className="d-flex justify-content-between align-items-start mb-2 pb-2 border-bottom">
              <div>
                <p className="mb-1 fw-semibold">{r.organizationName}</p>
                <small className="text-muted">Contact: {r.employerFullName}</small>
                {r.status === 'Rejected' && r.adminNotes && (
                  <p className="small text-danger mb-0 mt-1">Reason: {r.adminNotes}</p>
                )}
              </div>
              <span className={`badge ${REQUEST_STATUS_BADGE[r.status] || 'bg-secondary'}`}>{r.status}</span>
            </div>
          ))}
        </div>
      )}

      {/* Approved somewhere → show the scored internal-only job list */}
      {jobs !== null ? (
        jobs.length === 0 ? (
          <div className="text-center text-muted py-5">
            <p>No internal openings right now.</p>
            <small>Check back later, or update your profile with skills to improve matches.</small>
          </div>
        ) : (
          jobs.map(job => (
            <div key={job.jobId} className="card mb-3 shadow-sm">
              <div className="card-body d-flex justify-content-between align-items-start">
                <div>
                  <h5 className="mb-1">{job.title}</h5>
                  <p className="text-muted mb-1">{job.companyName} — {job.location}</p>
                  {job.matchScore != null && (
                    <span className="badge bg-success me-2">{Math.round(job.matchScore)}% match</span>
                  )}
                  <span className="badge bg-primary me-2">Internal</span>
                  <span className="badge bg-secondary me-2">{job.jobType}</span>
                  <span className="badge bg-light text-dark border">{job.salaryRange}</span>
                </div>
                <button className="btn btn-outline-primary btn-sm"
                  onClick={() => navigate(`/jobseeker/jobs/${job.jobId}`)}>
                  View Details
                </button>
              </div>
            </div>
          ))
        )
      ) : hasApprovedOrPendingRequest ? (
        <div className="text-center text-muted py-5">
          <p>Your request is still pending review.</p>
          <small>Once your organization admin approves it, internal job listings will appear here.</small>
        </div>
      ) : organizations.length === 0 ? (
        /*
         * Enterprise Architecture Refactor, Phase 9 (item 2): GET /internal-mobility/organizations
         * now only returns organizations that have actually hired this candidate (Status =
         * "Hired" on one of their Applications) — being merely Approved as an organization on the
         * platform is no longer enough to request to join it. An empty list here means the
         * candidate hasn't been hired anywhere yet, not that there's nothing on the platform.
         */
        <div className="text-center text-muted py-5">
          <p>You're not eligible to request internal-employee status yet.</p>
          <small>
            Apply for an open role and get hired — once an employer marks your application as
            Hired, that organization will appear here and you'll be able to submit a request.
          </small>
        </div>
      ) : (
        /* Hired by at least one organization, and no Pending request — show the join flow */
        <div className="card p-3 shadow-sm">
          <h6 className="mb-1">Request to Join an Organization</h6>
          <p className="text-muted small mb-3">
            Pick the organization that hired you and the employer contact who can vouch for you —
            your organization admin will review and approve or reject the request.
          </p>
          <form onSubmit={handleSubmitRequest}>
            <div className="mb-3">
              <label className="form-label">Organization</label>
              <select className="form-select" value={form.organizationId} onChange={handleOrganizationChange}>
                <option value="">-- Select organization --</option>
                {organizations.map(org => (
                  <option key={org.organizationId} value={org.organizationId}>{org.name}</option>
                ))}
              </select>
            </div>
            <div className="mb-3">
              <label className="form-label">Employer Contact</label>
              <select className="form-select" value={form.employerProfileId}
                disabled={!form.organizationId || employersLoading}
                onChange={e => setForm({ ...form, employerProfileId: e.target.value })}>
                <option value="">{employersLoading ? 'Loading...' : '-- Select employer contact --'}</option>
                {employers.map(emp => (
                  <option key={emp.employerProfileId} value={emp.employerProfileId}>
                    {emp.fullName}{emp.designation ? ` — ${emp.designation}` : ''}{emp.departmentName ? ` (${emp.departmentName})` : ''}
                  </option>
                ))}
              </select>
              {form.organizationId && !employersLoading && employers.length === 0 && (
                <small className="text-muted">No active employers found for this organization.</small>
              )}
            </div>
            <div className="mb-3">
              <label className="form-label">Notes <small className="text-muted">(optional)</small></label>
              <textarea className="form-control" rows={3} value={form.notes}
                onChange={e => setForm({ ...form, notes: e.target.value })}
                placeholder="e.g. joined as a full-time employee on..." />
            </div>
            <button type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? 'Submitting...' : 'Submit Request'}
            </button>
          </form>
        </div>
      )}
    </div>
  )
}
