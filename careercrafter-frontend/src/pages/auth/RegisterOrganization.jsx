import { FaEye, FaEyeSlash } from 'react-icons/fa'
import { useState } from 'react'
import { useNavigate, Link } from 'react-router-dom'
import api from '../../services/api'
import { useAuth } from '../../context/AuthContext'

export default function RegisterOrganization() {
  const navigate = useNavigate()
  const { login } = useAuth()

  const [form, setForm] = useState({
    organizationName: '', officialEmail: '', website: '', description: '',
    adminFullName: '', adminEmail: '', adminPassword: '', confirmPassword: ''
  })
  const [errors, setErrors] = useState({})
  const [serverError, setServerError] = useState('')
  const [loading, setLoading] = useState(false)
  const [showPassword, setShowPassword] = useState(false)

  const validate = () => {
    const errs = {}
    if (!form.organizationName.trim()) errs.organizationName = 'Organization name is required.'
    if (!form.officialEmail) errs.officialEmail = 'Official email is required.'
    else if (!/\S+@\S+\.\S+/.test(form.officialEmail)) errs.officialEmail = 'Enter a valid email.'
    if (!form.adminFullName.trim()) errs.adminFullName = 'Your full name is required.'
    if (!form.adminEmail) errs.adminEmail = 'Your login email is required.'
    else if (!/\S+@\S+\.\S+/.test(form.adminEmail)) errs.adminEmail = 'Enter a valid email.'
    if (!form.adminPassword) errs.adminPassword = 'Password is required.'
    else if (form.adminPassword.length < 8) errs.adminPassword = 'Password must be at least 8 characters.'
    else if (!/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).+$/.test(form.adminPassword))
      errs.adminPassword = 'Must include uppercase, lowercase, number and special character.'
    if (form.adminPassword !== form.confirmPassword) errs.confirmPassword = 'Passwords do not match.'
    return errs
  }

  const handleChange = (e) => {
    setForm({ ...form, [e.target.name]: e.target.value })
    setErrors({ ...errors, [e.target.name]: '' })
    setServerError('')
  }

  const handleSubmit = async (e) => {
    e.preventDefault()
    const errs = validate()
    if (Object.keys(errs).length > 0) { setErrors(errs); return }

    setLoading(true)
    try {
      const res = await api.post('/auth/register-organization', {
        organizationName: form.organizationName,
        officialEmail: form.officialEmail,
        website: form.website || null,
        description: form.description || null,
        adminFullName: form.adminFullName,
        adminEmail: form.adminEmail,
        adminPassword: form.adminPassword
      })

      login(res.data)
      navigate('/organization/pending')
    } catch (err) {
      setServerError(err.response?.data?.message || 'Organization registration failed. Please try again.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <>
      <h5 className="text-center mb-1">Register your organization</h5>
      <p className="text-center text-muted small mb-3">
        You'll become this organization's admin once a Platform Admin verifies it.
      </p>
      {serverError && <div className="alert alert-danger">{serverError}</div>}
      <form onSubmit={handleSubmit} noValidate>
        <div className="mb-3">
          <label className="form-label">Organization Name</label>
          <input
            type="text" name="organizationName"
            className={`form-control ${errors.organizationName ? 'is-invalid' : ''}`}
            placeholder="e.g. Hexaware Technologies"
            value={form.organizationName} onChange={handleChange}
          />
          {errors.organizationName && <div className="invalid-feedback">{errors.organizationName}</div>}
        </div>
        <div className="mb-3">
          <label className="form-label">Official Organization Email</label>
          <input
            type="email" name="officialEmail"
            className={`form-control ${errors.officialEmail ? 'is-invalid' : ''}`}
            placeholder="hr@yourcompany.com"
            value={form.officialEmail} onChange={handleChange}
          />
          {errors.officialEmail && <div className="invalid-feedback">{errors.officialEmail}</div>}
        </div>
        <div className="mb-3">
          <label className="form-label">Website <span className="text-muted">(optional)</span></label>
          <input
            type="text" name="website"
            className="form-control"
            placeholder="https://www.yourcompany.com"
            value={form.website} onChange={handleChange}
          />
        </div>
        <div className="mb-3">
          <label className="form-label">Description <span className="text-muted">(optional)</span></label>
          <textarea
            name="description" rows={2}
            className="form-control"
            placeholder="A short description of your organization"
            value={form.description} onChange={handleChange}
          />
        </div>
        <hr />
        <p className="text-muted small mb-2">Your admin login</p>
        <div className="mb-3">
          <label className="form-label">Your Full Name</label>
          <input
            type="text" name="adminFullName"
            className={`form-control ${errors.adminFullName ? 'is-invalid' : ''}`}
            placeholder="Enter your full name"
            value={form.adminFullName} onChange={handleChange}
          />
          {errors.adminFullName && <div className="invalid-feedback">{errors.adminFullName}</div>}
        </div>
        <div className="mb-3">
          <label className="form-label">Your Login Email</label>
          <input
            type="email" name="adminEmail"
            className={`form-control ${errors.adminEmail ? 'is-invalid' : ''}`}
            placeholder="you@yourcompany.com"
            value={form.adminEmail} onChange={handleChange}
          />
          {errors.adminEmail && <div className="invalid-feedback">{errors.adminEmail}</div>}
        </div>
        <div className="mb-3">
          <label className="form-label">Password</label>
          <div className="input-group">
            <input
              type={showPassword ? 'text' : 'password'}
              name="adminPassword"
              className={`form-control ${errors.adminPassword ? 'is-invalid' : ''}`}
              placeholder="Create a password"
              value={form.adminPassword}
              onChange={handleChange}
              style={{ borderRight: 'none' }}
            />
            <span
              className={`input-group-text bg-white border-start-0 ${errors.adminPassword ? 'border-danger' : ''}`}
              style={{ cursor: 'pointer', color: '#6c757d' }}
              onClick={() => setShowPassword(!showPassword)}
            >
              {showPassword ? <FaEyeSlash /> : <FaEye />}
            </span>
          </div>
          {errors.adminPassword && <div className="text-danger small mt-1">{errors.adminPassword}</div>}
        </div>
        <div className="mb-3">
          <label className="form-label">Confirm Password</label>
          <input
            type="password" name="confirmPassword"
            className={`form-control ${errors.confirmPassword ? 'is-invalid' : ''}`}
            placeholder="Re-enter your password"
            value={form.confirmPassword} onChange={handleChange}
          />
          {errors.confirmPassword && <div className="invalid-feedback">{errors.confirmPassword}</div>}
        </div>
        <button type="submit" className="btn btn-primary w-100" disabled={loading}>
          {loading ? 'Submitting...' : 'Register Organization'}
        </button>
      </form>
      <p className="text-center mt-3 mb-0">
        Not registering a company? <Link to="/register">Register as a Job Seeker</Link>
      </p>
      <p className="text-center mt-2 mb-0">
        Already have an account? <Link to="/login">Login</Link>
      </p>
    </>
  )
}
