import { useState, useEffect, Fragment } from 'react'
import api from '../../services/api'
import useAutoDismissMessage from '../../hooks/useAutoDismissMessage'

/**
 * Organization Admin's main workspace (Enterprise Architecture Refactor, Phase 7): manage the
 * organization's own Employers and Departments, and review internal-employee requests submitted
 * by Job Seekers via the Internal Mobility picker (InternalMobilityController). Every call here
 * hits the org-scoped OrganizationAdminController from Phase 4 — the server derives the caller's
 * OrganizationId from the JWT, so there is no organization id to pass or guess. Only reachable
 * once a Platform Admin has approved the organization (see Login.jsx / App.jsx routing); Pending,
 * Rejected, and Suspended organizations are routed to OrganizationPendingVerification instead.
 */

const EMPLOYER_STATUS_BADGE = { Active: 'bg-success', Disabled: 'bg-secondary' }
const REQUEST_STATUS_BADGE = { Pending: 'bg-warning text-dark', Approved: 'bg-success', Rejected: 'bg-danger', Removed: 'bg-secondary' }
const EMAIL_REGEX = /\S+@\S+\.\S+/
const PASSWORD_REGEX = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).+$/

export default function OrganizationDashboard() {
  const [activeTab, setActiveTab] = useState('employers')
  const [loading, setLoading] = useState(true)
  const [message, setMessage] = useState(null)
  useAutoDismissMessage(message, setMessage)

  const [employers, setEmployers] = useState([])
  const [departments, setDepartments] = useState([])
  const [requests, setRequests] = useState([])
  const [requestStatusFilter, setRequestStatusFilter] = useState('Pending')

  // --- Add Employer ---
  const [showAddEmployer, setShowAddEmployer] = useState(false)
  const emptyEmployerForm = { fullName: '', email: '', password: '', departmentId: '', designation: '' }
  const [employerForm, setEmployerForm] = useState(emptyEmployerForm)
  const [employerFormErrors, setEmployerFormErrors] = useState({})
  const [savingEmployer, setSavingEmployer] = useState(false)

  // --- Add Department ---
  const [showAddDepartment, setShowAddDepartment] = useState(false)
  const [departmentName, setDepartmentName] = useState('')
  const [departmentNameError, setDepartmentNameError] = useState('')
  const [savingDepartment, setSavingDepartment] = useState(false)

  // --- Employee request review ---
  const [expandedRequestId, setExpandedRequestId] = useState(null)
  const [reviewAction, setReviewAction] = useState(null) // 'approve' | 'reject'
  const emptyReviewForm = { employeeCode: '', departmentId: '', adminNotes: '' }
  const [reviewForm, setReviewForm] = useState(emptyReviewForm)
  const [reviewFormError, setReviewFormError] = useState('')
  const [savingReview, setSavingReview] = useState(false)

  const fetchEmployers = () => api.get('/organization-admin/employers').then(res => setEmployers(res.data))
  const fetchDepartments = () => api.get('/organization-admin/departments').then(res => setDepartments(res.data))
  const fetchRequests = (status) =>
    api.get('/organization-admin/employee-requests', { params: status ? { status } : {} }).then(res => setRequests(res.data))

  useEffect(() => {
    Promise.all([fetchEmployers(), fetchDepartments(), fetchRequests(requestStatusFilter)])
      .catch(err => console.error(err))
      .finally(() => setLoading(false))
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    if (loading) return
    fetchRequests(requestStatusFilter).catch(err => console.error(err))
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [requestStatusFilter])

  // ---------- Employer handlers ----------

  const validateEmployerForm = () => {
    const errs = {}
    if (!employerForm.fullName.trim()) errs.fullName = 'Full name is required.'
    if (!employerForm.email) errs.email = 'Email is required.'
    else if (!EMAIL_REGEX.test(employerForm.email)) errs.email = 'Enter a valid email.'
    if (!employerForm.password) errs.password = 'Password is required.'
    else if (employerForm.password.length < 8) errs.password = 'Password must be at least 8 characters.'
    else if (!PASSWORD_REGEX.test(employerForm.password))
      errs.password = 'Must include uppercase, lowercase, number and special character.'
    return errs
  }

  const handleEmployerFormChange = (e) => {
    setEmployerForm({ ...employerForm, [e.target.name]: e.target.value })
    setEmployerFormErrors({ ...employerFormErrors, [e.target.name]: '' })
  }

  const handleCreateEmployer = async (e) => {
    e.preventDefault()
    const errs = validateEmployerForm()
    if (Object.keys(errs).length > 0) { setEmployerFormErrors(errs); return }

    setSavingEmployer(true)
    try {
      await api.post('/organization-admin/employers', {
        fullName: employerForm.fullName,
        email: employerForm.email,
        password: employerForm.password,
        departmentId: employerForm.departmentId ? Number(employerForm.departmentId) : null,
        designation: employerForm.designation || null
      })
      await fetchEmployers()
      setEmployerForm(emptyEmployerForm)
      setShowAddEmployer(false)
      setMessage({ type: 'success', text: 'Employer account created.' })
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to create employer.' })
    } finally {
      setSavingEmployer(false)
    }
  }

  const handleToggleEmployerStatus = async (employer) => {
    const isActive = employer.status === 'Active'
    if (isActive && !window.confirm(`Disable ${employer.fullName}? They will no longer be able to log in or post jobs.`)) return
    try {
      const path = isActive
        ? `/organization-admin/employers/${employer.employerProfileId}/disable`
        : `/organization-admin/employers/${employer.employerProfileId}/enable`
      await api.patch(path)
      await fetchEmployers()
      setMessage({ type: 'success', text: `${employer.fullName} ${isActive ? 'disabled' : 're-enabled'}.` })
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to update employer status.' })
    }
  }

  // ---------- Department handlers ----------

  const handleCreateDepartment = async (e) => {
    e.preventDefault()
    if (!departmentName.trim()) { setDepartmentNameError('Department name is required.'); return }

    setSavingDepartment(true)
    try {
      await api.post('/organization-admin/departments', { name: departmentName })
      await fetchDepartments()
      setDepartmentName('')
      setDepartmentNameError('')
      setShowAddDepartment(false)
      setMessage({ type: 'success', text: 'Department created.' })
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to create department.' })
    } finally {
      setSavingDepartment(false)
    }
  }

  // ---------- Employee request handlers ----------

  const openReview = (request, action) => {
    setExpandedRequestId(request.employeeOrganizationId)
    setReviewAction(action)
    setReviewForm({ employeeCode: '', departmentId: request.departmentId ? String(request.departmentId) : '', adminNotes: '' })
    setReviewFormError('')
  }

  const closeReview = () => {
    setExpandedRequestId(null)
    setReviewAction(null)
    setReviewForm(emptyReviewForm)
    setReviewFormError('')
  }

  const handleSubmitReview = async (request) => {
    if ((reviewAction === 'reject' || reviewAction === 'remove') && !reviewForm.adminNotes.trim()) {
      setReviewFormError(reviewAction === 'reject' ? 'A rejection reason is required.' : 'A reason for removal is required.')
      return
    }

    setSavingReview(true)
    try {
      if (reviewAction === 'approve') {
        await api.patch(`/organization-admin/employee-requests/${request.employeeOrganizationId}/approve`, {
          employeeCode: reviewForm.employeeCode || null,
          departmentId: reviewForm.departmentId ? Number(reviewForm.departmentId) : null,
          adminNotes: reviewForm.adminNotes || null
        })
        setMessage({ type: 'success', text: `Approved ${request.jobSeekerFullName} as an internal employee.` })
      } else if (reviewAction === 'reject') {
        await api.patch(`/organization-admin/employee-requests/${request.employeeOrganizationId}/reject`, {
          adminNotes: reviewForm.adminNotes
        })
        setMessage({ type: 'success', text: `Rejected ${request.jobSeekerFullName}'s request.` })
      } else {
        // Enterprise Architecture Refactor, Phase 9 (item 4): revoke a previously-Approved
        // internal employee's membership — distinct endpoint/status from reject, since this
        // acts on someone who was already approved, not a still-Pending request.
        await api.patch(`/organization-admin/employee-requests/${request.employeeOrganizationId}/remove`, {
          adminNotes: reviewForm.adminNotes
        })
        setMessage({ type: 'success', text: `Removed ${request.jobSeekerFullName}'s internal-employee status.` })
      }
      await fetchRequests(requestStatusFilter)
      closeReview()
    } catch (err) {
      setReviewFormError(err.response?.data?.message || 'Failed to submit review.')
    } finally {
      setSavingReview(false)
    }
  }

  if (loading) return <div className="text-center py-5"><div className="spinner-border text-primary" /></div>

  return (
    <div>
      <h4 className="mb-4">Organization Dashboard</h4>
      {message && (
        <div className={`alert alert-${message.type} d-flex justify-content-between align-items-center`}>
          <span>{message.text}</span>
          <button type="button" className="btn-close" onClick={() => setMessage(null)} />
        </div>
      )}

      <ul className="nav nav-tabs mb-4">
        {[
          { key: 'employers', label: `Employers (${employers.length})` },
          { key: 'departments', label: `Departments (${departments.length})` },
          { key: 'requests', label: 'Internal Employee Requests' }
        ].map(tab => (
          <li key={tab.key} className="nav-item">
            <button
              className={`nav-link ${activeTab === tab.key ? 'active' : ''}`}
              onClick={() => setActiveTab(tab.key)}>
              {tab.label}
            </button>
          </li>
        ))}
      </ul>

      {/* ---------- Employers tab ---------- */}
      {activeTab === 'employers' && (
        <div className="card shadow-sm">
          <div className="card-body">
            <div className="d-flex justify-content-between align-items-center mb-3">
              <h6 className="mb-0">Employers</h6>
              <button className="btn btn-primary btn-sm" onClick={() => setShowAddEmployer(!showAddEmployer)}>
                {showAddEmployer ? 'Cancel' : '+ Add Employer'}
              </button>
            </div>

            {showAddEmployer && (
              <form onSubmit={handleCreateEmployer} className="border rounded p-3 mb-4 bg-light">
                <div className="row g-3">
                  <div className="col-md-6">
                    <label className="form-label">Full Name</label>
                    <input
                      type="text" name="fullName"
                      className={`form-control ${employerFormErrors.fullName ? 'is-invalid' : ''}`}
                      value={employerForm.fullName} onChange={handleEmployerFormChange}
                    />
                    {employerFormErrors.fullName && <div className="invalid-feedback">{employerFormErrors.fullName}</div>}
                  </div>
                  <div className="col-md-6">
                    <label className="form-label">Login Email</label>
                    <input
                      type="email" name="email"
                      className={`form-control ${employerFormErrors.email ? 'is-invalid' : ''}`}
                      value={employerForm.email} onChange={handleEmployerFormChange}
                    />
                    {employerFormErrors.email && <div className="invalid-feedback">{employerFormErrors.email}</div>}
                  </div>
                  <div className="col-md-6">
                    <label className="form-label">Temporary Password</label>
                    <input
                      type="password" name="password"
                      className={`form-control ${employerFormErrors.password ? 'is-invalid' : ''}`}
                      value={employerForm.password} onChange={handleEmployerFormChange}
                    />
                    {employerFormErrors.password && <div className="invalid-feedback">{employerFormErrors.password}</div>}
                  </div>
                  <div className="col-md-3">
                    <label className="form-label">Department <span className="text-muted">(optional)</span></label>
                    <select name="departmentId" className="form-select" value={employerForm.departmentId} onChange={handleEmployerFormChange}>
                      <option value="">— None —</option>
                      {departments.map(d => <option key={d.departmentId} value={d.departmentId}>{d.name}</option>)}
                    </select>
                  </div>
                  <div className="col-md-3">
                    <label className="form-label">Designation <span className="text-muted">(optional)</span></label>
                    <input
                      type="text" name="designation"
                      className="form-control"
                      placeholder="e.g. Hiring Manager"
                      value={employerForm.designation} onChange={handleEmployerFormChange}
                    />
                  </div>
                </div>
                <button type="submit" className="btn btn-primary mt-3" disabled={savingEmployer}>
                  {savingEmployer ? 'Creating...' : 'Create Employer'}
                </button>
              </form>
            )}

            {employers.length === 0 ? (
              <div className="text-center text-muted py-4">No employers yet. Add your first one above.</div>
            ) : (
              <div className="table-responsive">
                <table className="table table-hover align-middle">
                  <thead className="table-light">
                    <tr>
                      <th>Name</th>
                      <th>Email</th>
                      <th>Department</th>
                      <th>Designation</th>
                      <th>Status</th>
                      <th>Active Jobs</th>
                      <th></th>
                    </tr>
                  </thead>
                  <tbody>
                    {employers.map(emp => (
                      <tr key={emp.employerProfileId}>
                        <td>{emp.fullName}</td>
                        <td>{emp.email}</td>
                        <td>{emp.departmentName || <span className="text-muted">—</span>}</td>
                        <td>{emp.designation || <span className="text-muted">—</span>}</td>
                        <td><span className={`badge ${EMPLOYER_STATUS_BADGE[emp.status] || 'bg-secondary'}`}>{emp.status}</span></td>
                        <td>{emp.activeJobCount}</td>
                        <td className="text-end">
                          {emp.status === 'Active' ? (
                            <button className="btn btn-outline-danger btn-sm" onClick={() => handleToggleEmployerStatus(emp)}>Disable</button>
                          ) : (
                            <button className="btn btn-outline-success btn-sm" onClick={() => handleToggleEmployerStatus(emp)}>Re-enable</button>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}

      {/* ---------- Departments tab ---------- */}
      {activeTab === 'departments' && (
        <div className="card shadow-sm">
          <div className="card-body">
            <div className="d-flex justify-content-between align-items-center mb-3">
              <h6 className="mb-0">Departments</h6>
              <button className="btn btn-primary btn-sm" onClick={() => setShowAddDepartment(!showAddDepartment)}>
                {showAddDepartment ? 'Cancel' : '+ Add Department'}
              </button>
            </div>

            {showAddDepartment && (
              <form onSubmit={handleCreateDepartment} className="border rounded p-3 mb-4 bg-light d-flex gap-2 align-items-start">
                <div className="flex-grow-1">
                  <input
                    type="text"
                    className={`form-control ${departmentNameError ? 'is-invalid' : ''}`}
                    placeholder="e.g. Engineering"
                    value={departmentName}
                    onChange={(e) => { setDepartmentName(e.target.value); setDepartmentNameError('') }}
                  />
                  {departmentNameError && <div className="invalid-feedback">{departmentNameError}</div>}
                </div>
                <button type="submit" className="btn btn-primary" disabled={savingDepartment}>
                  {savingDepartment ? 'Creating...' : 'Create'}
                </button>
              </form>
            )}

            {departments.length === 0 ? (
              <div className="text-center text-muted py-4">No departments yet. Add your first one above.</div>
            ) : (
              <div className="table-responsive">
                <table className="table table-hover align-middle">
                  <thead className="table-light">
                    <tr>
                      <th>Name</th>
                      <th>Employers</th>
                      <th>Internal Employees</th>
                      <th>Created</th>
                    </tr>
                  </thead>
                  <tbody>
                    {departments.map(dept => (
                      <tr key={dept.departmentId}>
                        <td>{dept.name}</td>
                        <td>{dept.employerCount}</td>
                        <td>{dept.employeeCount}</td>
                        <td>{dept.createdAt ? new Date(dept.createdAt).toLocaleDateString() : '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}

      {/* ---------- Internal Employee Requests tab ---------- */}
      {activeTab === 'requests' && (
        <div className="card shadow-sm">
          <div className="card-body">
            <div className="d-flex justify-content-between align-items-center mb-3">
              <h6 className="mb-0">Internal Employee Requests</h6>
              <select
                className="form-select form-select-sm"
                style={{ width: 'auto' }}
                value={requestStatusFilter}
                onChange={(e) => setRequestStatusFilter(e.target.value)}
              >
                <option value="Pending">Pending</option>
                <option value="Approved">Approved</option>
                <option value="Rejected">Rejected</option>
                <option value="Removed">Removed</option>
                <option value="">All</option>
              </select>
            </div>

            {requests.length === 0 ? (
              <div className="text-center text-muted py-4">No {requestStatusFilter ? requestStatusFilter.toLowerCase() : ''} requests.</div>
            ) : (
              <div className="table-responsive">
                <table className="table table-hover align-middle">
                  <thead className="table-light">
                    <tr>
                      <th>Candidate</th>
                      <th>Requested Employer</th>
                      <th>Notes</th>
                      <th>Status</th>
                      <th>Submitted</th>
                      <th></th>
                    </tr>
                  </thead>
                  <tbody>
                    {requests.map(req => (
                      <Fragment key={req.employeeOrganizationId}>
                        <tr>
                          <td>
                            {req.jobSeekerFullName}
                            <div className="text-muted small">{req.jobSeekerEmail}</div>
                          </td>
                          <td>
                            {req.employerFullName}
                            {req.departmentName && <div className="text-muted small">{req.departmentName}</div>}
                          </td>
                          <td className="text-muted small">{req.notes || '—'}</td>
                          <td><span className={`badge ${REQUEST_STATUS_BADGE[req.status] || 'bg-secondary'}`}>{req.status}</span></td>
                          <td>{req.createdAt ? new Date(req.createdAt).toLocaleDateString() : '—'}</td>
                          <td className="text-end">
                            {req.status === 'Pending' && expandedRequestId !== req.employeeOrganizationId && (
                              <div className="d-flex gap-2 justify-content-end">
                                <button className="btn btn-outline-success btn-sm" onClick={() => openReview(req, 'approve')}>Approve</button>
                                <button className="btn btn-outline-danger btn-sm" onClick={() => openReview(req, 'reject')}>Reject</button>
                              </div>
                            )}
                            {req.status === 'Approved' && expandedRequestId !== req.employeeOrganizationId && (
                              <button className="btn btn-outline-danger btn-sm" onClick={() => openReview(req, 'remove')}>Remove</button>
                            )}
                          </td>
                        </tr>
                        {expandedRequestId === req.employeeOrganizationId && (
                          <tr>
                            <td colSpan={6} className="bg-light">
                              <div className="p-3">
                                {reviewFormError && <div className="alert alert-danger py-2">{reviewFormError}</div>}
                                {reviewAction === 'approve' ? (
                                  <div className="row g-3">
                                    <div className="col-md-4">
                                      <label className="form-label small">Employee Code <span className="text-muted">(optional)</span></label>
                                      <input
                                        type="text" className="form-control form-control-sm"
                                        value={reviewForm.employeeCode}
                                        onChange={(e) => setReviewForm({ ...reviewForm, employeeCode: e.target.value })}
                                      />
                                    </div>
                                    <div className="col-md-4">
                                      <label className="form-label small">Department <span className="text-muted">(optional)</span></label>
                                      <select
                                        className="form-select form-select-sm"
                                        value={reviewForm.departmentId}
                                        onChange={(e) => setReviewForm({ ...reviewForm, departmentId: e.target.value })}
                                      >
                                        <option value="">— None —</option>
                                        {departments.map(d => <option key={d.departmentId} value={d.departmentId}>{d.name}</option>)}
                                      </select>
                                    </div>
                                    <div className="col-md-4">
                                      <label className="form-label small">Admin Notes <span className="text-muted">(optional)</span></label>
                                      <input
                                        type="text" className="form-control form-control-sm"
                                        value={reviewForm.adminNotes}
                                        onChange={(e) => setReviewForm({ ...reviewForm, adminNotes: e.target.value })}
                                      />
                                    </div>
                                  </div>
                                ) : (
                                  <div>
                                    <label className="form-label small">
                                      {reviewAction === 'remove' ? 'Reason for Removal' : 'Rejection Reason'} <span className="text-danger">*</span>
                                    </label>
                                    <textarea
                                      className="form-control form-control-sm" rows={2}
                                      value={reviewForm.adminNotes}
                                      onChange={(e) => setReviewForm({ ...reviewForm, adminNotes: e.target.value })}
                                    />
                                  </div>
                                )}
                                <div className="d-flex gap-2 mt-3">
                                  <button
                                    className={`btn btn-sm ${reviewAction === 'approve' ? 'btn-success' : 'btn-danger'}`}
                                    disabled={savingReview}
                                    onClick={() => handleSubmitReview(req)}
                                  >
                                    {savingReview
                                      ? 'Submitting...'
                                      : reviewAction === 'approve'
                                        ? 'Confirm Approval'
                                        : reviewAction === 'remove'
                                          ? 'Confirm Removal'
                                          : 'Confirm Rejection'}
                                  </button>
                                  <button className="btn btn-outline-secondary btn-sm" onClick={closeReview} disabled={savingReview}>Cancel</button>
                                </div>
                              </div>
                            </td>
                          </tr>
                        )}
                      </Fragment>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  )
}
