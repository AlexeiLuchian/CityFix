import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

interface TeamMember {
  name: string;
  role: string;
  bio: string;
  testimonial: string;
  photoUrl: string;
  initials: string;
  avatarClass: string;
}

@Component({
  selector: 'app-about-us',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './about-us.html',
  styleUrl: './about-us.scss'
})
export class AboutUsComponent {

  // Rolurile si descrierile de mai jos sunt extrase din istoricul real de
  // commit-uri Azure DevOps (CityFix repo), nu mai sunt presupuneri.
  readonly team: TeamMember[] = [
    {
      name: 'Laurențiu',
      role: 'Backend & Database Infrastructure',
      bio: 'ceva', // TODO: bio scrisa de Laurentiu
      testimonial: 'Working on this project gave me genuine hope for my future in IT. Experiencing the web development process firsthand showed me that it is much more complex and nuanced than I initially expected. It made me realize that this level of problem-solving isn\'t easily automated, and human expertise won\'t be replaced by AI anytime soon.',
      photoUrl: '/images/about-us/team/laurentiu.png',
      initials: 'L',
      avatarClass: 'avatar-blue'
    },
    {
      name: 'Karla',
      role: 'Frontend Developer',
      bio: 'ceva', // TODO: bio scrisa de Karla
      testimonial: 'Working on this project showed me how a real production pipeline works and how much a hard-working team in the back matters. Every step - from databases and backend to building an intuitive frontend - was such a rewarding journey. Sure, there were some frustrating bugs along the way, but seeing what we built together makes it all worth it.',
      photoUrl: '/images/about-us/team/karla.png',
      initials: 'K',
      avatarClass: 'avatar-teal'
    },
    {
      name: 'Alexei',
      role: 'Backend & Security',
      bio: 'ceva', // TODO: bio scrisa de Alexei
      testimonial: "Initially I thought this project wouldn't teach me anything, but as time passed, I realised how little I know about what it really means to be a developer. Thanks to all the mentors for teaching the best practices, and more importantly for guiding me towards what career to pursue.",
      photoUrl: '/images/about-us/team/alexei.png',
      initials: 'A',
      avatarClass: 'avatar-green'
    },
    {
      name: 'Alexandra',
      role: 'Frontend Developer',
      bio: 'ceva', // TODO: bio scrisa de Alexandra
      testimonial: 'This project showed me what working in a real development team truly means. It was my first time collaborating with people I didn\'t already know, and learning to adapt to different working styles and perspectives was both challenging and rewarding. From building features to solving unexpected problems together, every step helped me grow as a developer. I\'m leaving this experience with stronger technical skills, and a better understanding of what it takes to succeed as part of a real team.',
      photoUrl: '/images/about-us/team/alexandra.png',
      initials: 'A',
      avatarClass: 'avatar-orange'
    },
    {
      name: 'Gabi',
      role: 'Full-Stack Developer',
      bio: 'ceva', // TODO: bio scrisa de Gabi
      testimonial: 'This was the first time I worked on a project that people would actually use, and it changed the way I look at every part of an application. The team made a big difference, because whenever I got stuck there was always someone willing to help, usually someone who had already dealt with a similar problem before. I learned a lot along the way, and I am glad I got to be part of it.',
      photoUrl: '/images/about-us/team/gabi.png',
      initials: 'G',
      avatarClass: 'avatar-purple'
    }
  ];

}