import { Routes, Route, Navigate } from 'react-router-dom'
import { useAuth } from './auth/AuthContext'
import Layout from './components/Layout'
import Login from './pages/Login'
import Home from './pages/Home'
import AllCalls from './pages/AllCalls'
import MaskedCall from './pages/MaskedCall'
import DirectPlanner from './pages/DirectPlanner'
import RoutingCalls from './pages/RoutingCalls'
import ProjectSettings from './pages/ProjectSettings'
import WeaviateDbs from './pages/WeaviateDbs'
import WeaviateDbDetail from './pages/WeaviateDbDetail'

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { token } = useAuth()
  if (!token) return <Navigate to="/login" replace />
  return <>{children}</>
}

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route
        path="/"
        element={
          <ProtectedRoute>
            <Layout />
          </ProtectedRoute>
        }
      >
        <Route index element={<Home />} />
        <Route path="calls" element={<AllCalls />} />
        <Route path="calls/masked" element={<MaskedCall />} />
        <Route path="calls/direct-planner" element={<DirectPlanner />} />
        <Route path="routing" element={<RoutingCalls />} />
        <Route path="project-settings" element={<ProjectSettings />} />
        <Route path="weaviatedbs" element={<WeaviateDbs />} />
        <Route path="weaviatedbs/:id" element={<WeaviateDbDetail />} />
        <Route path="virtual-pbx" element={<Navigate to="/project-settings" replace />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
