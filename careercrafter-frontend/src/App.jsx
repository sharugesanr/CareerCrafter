import { Routes, Route, Navigate } from 'react-router-dom'
import AuthLayout from './layouts/AuthLayout'
import MainLayout from './layouts/MainLayout'
import ProtectedRoute from './components/ProtectedRoute'
import Login from './pages/auth/Login'
import Register from './pages/auth/Register'
import RegisterOrganization from './pages/auth/RegisterOrganization'
import ForgotPassword from './pages/auth/ForgotPassword'
import OrganizationPendingVerification from './pages/organization/OrganizationPendingVerification'
import OrganizationDashboard from './pages/organization/OrganizationDashboard'
import JobSearch from './pages/jobseeker/JobSearch'
import JobDetail from './pages/jobseeker/JobDetail'

import MyApplications from './pages/jobseeker/MyApplications'
import Profile from './pages/jobseeker/Profile'
import RecommendedJobs from './pages/jobseeker/RecommendedJobs'
import Resumes from './pages/jobseeker/Resumes'
import InternalMobility from './pages/jobseeker/InternalMobility'
import CareerAdvisor from './pages/jobseeker/CareerAdvisor'
import LearningRecommendations from './pages/jobseeker/LearningRecommendations'

import EmployerProfile from './pages/employer/EmployerProfile'
import PostJob from './pages/employer/PostJob'
import MyListings from './pages/employer/MyListings'
import EditJob from './pages/employer/EditJob'
import Applicants from './pages/employer/Applicants'

import AdminDashboard from './pages/admin/AdminDashboard'

import CandidateProfile from './pages/employer/CandidateProfile'

import NotFound from './pages/NotFound'
import Unauthorized from './pages/Unauthorized'

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<Navigate to="/login" replace />} />

      {/* Auth pages */}
      <Route element={<AuthLayout />}>
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route path="/register-organization" element={<RegisterOrganization />} />
        <Route path="/forgot-password" element={<ForgotPassword />} />
      </Route>

      {/* Organization Admin — pending/rejected/suspended landing page. No MainLayout: per spec,
          an unapproved organization's admin sees ONLY this, no nav, no other pages. */}
      <Route
        path="/organization/pending"
        element={<ProtectedRoute role="OrganizationAdmin"><OrganizationPendingVerification /></ProtectedRoute>}
      />

      {/* Organization Admin — real dashboard, only reachable once Platform Admin has approved
          the organization (Login.jsx only ever navigates here for an Approved org; a Pending/
          Rejected/Suspended org's admin is redirected to /organization/pending instead). */}
      <Route element={<ProtectedRoute role="OrganizationAdmin"><MainLayout /></ProtectedRoute>}>
        <Route path="/organization/dashboard" element={<OrganizationDashboard />} />
      </Route>

      {/* JobSeeker pages — add here later */}
      <Route element={<ProtectedRoute role="JobSeeker"><MainLayout /></ProtectedRoute>}>
        <Route path="/jobseeker/jobs" element={<JobSearch />} />
        <Route path="/jobseeker/jobs/:id" element={<JobDetail />} />
        <Route path="/jobseeker/jobs/:id/learning" element={<LearningRecommendations />} />
        <Route path="/jobseeker/recommended" element={<RecommendedJobs/>} />
        <Route path="/jobseeker/applications" element={<MyApplications />} />
        <Route path="/jobseeker/resumes" element={<Resumes/>} />
        <Route path="/jobseeker/internal-mobility" element={<InternalMobility />} />
        <Route path="/jobseeker/career-advisor" element={<CareerAdvisor />} />
        <Route path="/jobseeker/profile" element={<Profile/>} />
      </Route>

      {/* Employer pages — add here later */}
      <Route element={<ProtectedRoute role="Employer"><MainLayout /></ProtectedRoute>}>
        <Route path="/employer/listings" element={<MyListings />} />
        <Route path="/employer/post-job" element={<PostJob />} />
        <Route path="/employer/edit-job/:id" element={<EditJob />} />
        <Route path="/employer/applicants/:jobId" element={<Applicants />} />
        <Route path="/employer/profile" element={<EmployerProfile />} />
        <Route path="/employer/candidate-profile/:applicationId" element={<CandidateProfile />} />
      </Route>

      {/* Platform Admin */}
      <Route element={<ProtectedRoute role="PlatformAdmin"><MainLayout /></ProtectedRoute>}>
        <Route path="/admin/dashboard" element={<AdminDashboard />} />
      </Route>

      <Route path="/unauthorized" element={<Unauthorized />} />
      <Route path="*" element={<NotFound />} />
    </Routes>
  )
}