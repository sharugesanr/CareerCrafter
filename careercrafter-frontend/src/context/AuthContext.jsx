import { createContext, useContext, useReducer } from 'react'

const AuthContext = createContext(null)

const initialState = {
  user: JSON.parse(localStorage.getItem('user')) || null,
  token: localStorage.getItem('token') || null,
  role: localStorage.getItem('role') || null,
  organizationId: localStorage.getItem('organizationId')
    ? Number(localStorage.getItem('organizationId'))
    : null,
  organizationVerificationStatus: localStorage.getItem('organizationVerificationStatus') || null,
}

function authReducer(state, action) {
  switch (action.type) {
    case 'LOGIN':
      localStorage.setItem('token', action.payload.token)
      localStorage.setItem('role', action.payload.role)
      localStorage.setItem('user', JSON.stringify(action.payload.user))
      if (action.payload.organizationId != null) {
        localStorage.setItem('organizationId', String(action.payload.organizationId))
      } else {
        localStorage.removeItem('organizationId')
      }
      if (action.payload.organizationVerificationStatus != null) {
        localStorage.setItem('organizationVerificationStatus', action.payload.organizationVerificationStatus)
      } else {
        localStorage.removeItem('organizationVerificationStatus')
      }
      return {
        token: action.payload.token,
        role: action.payload.role,
        user: action.payload.user,
        organizationId: action.payload.organizationId ?? null,
        organizationVerificationStatus: action.payload.organizationVerificationStatus ?? null,
      }
    case 'LOGOUT':
      localStorage.removeItem('token')
      localStorage.removeItem('role')
      localStorage.removeItem('user')
      localStorage.removeItem('organizationId')
      localStorage.removeItem('organizationVerificationStatus')
      return { user: null, token: null, role: null, organizationId: null, organizationVerificationStatus: null }
    default:
      return state
  }
}

export function AuthProvider({ children }) {
  const [state, dispatch] = useReducer(authReducer, initialState)

  const login = (data) => {
    dispatch({
      type: 'LOGIN',
      payload: {
        token: data.token,
        role: data.role,
        user: { userId: data.userId, fullName: data.fullName, email: data.email },
        organizationId: data.organizationId ?? null,
        organizationVerificationStatus: data.organizationVerificationStatus ?? null,
      },
    })
  }

  const logout = () => {
    dispatch({ type: 'LOGOUT' })
  }

  return (
    <AuthContext.Provider value={{ ...state, login, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  return useContext(AuthContext)
}